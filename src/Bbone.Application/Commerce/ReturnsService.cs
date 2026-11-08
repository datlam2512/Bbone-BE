using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

/// <summary>Returns reserve sold quantities. Warehouse acceptance and financial refunds are separate steps.</summary>
public sealed class ReturnsService(IBboneDb database, IActor actor, ApplicationOperations operations, TimeProvider clock)
{
    public async Task<object> DetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var request = Guard.Found(await database.ReturnRequests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken));
        Guard.Against(request.UserId != actor.UserId && !actor.Is(Roles.Admin, Roles.Commerce, Roles.Finance), "NOT_FOUND", "Không tìm thấy yêu cầu.", 404);
        return new { request, lines = await database.ReturnLines.AsNoTracking().Where(x => x.ReturnRequestId == id).ToListAsync(cancellationToken) };
    }

    public Task<Paged<ReturnRequest>> ListAsync(bool admin, PageRequest page, CancellationToken cancellationToken)
    {
        var query = database.ReturnRequests.AsNoTracking();
        if (!admin) query = query.Where(x => x.UserId == actor.UserId);
        return query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).PageAsync(page, cancellationToken);
    }

    public Task<ReturnRequest> CreateAsync(ReturnInput request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("return-create", key, request, async () =>
        {
            var order = Guard.Found(await database.Orders.SingleOrDefaultAsync(x => x.Id == request.OrderId && x.UserId == actor.UserId, cancellationToken));
            Guard.Against(order.Status is not (OrderStatus.Delivered or OrderStatus.Completed), "RETURN_UNAVAILABLE", "Đơn chưa giao thành công.", 409);
            Guard.Against(request.Lines.Length == 0 || request.Lines.Select(x => x.OrderLineId).Distinct().Count() != request.Lines.Length,
                "INVALID_LINES", "Cần danh sách dòng hàng không trùng.");
            var sold = await database.OrderLines.Where(x => x.OrderId == order.Id).ToListAsync(cancellationToken);
            foreach (var item in request.Lines)
            {
                Guard.Quantity(item.Quantity);
                var line = Guard.Found(sold.SingleOrDefault(x => x.Id == item.OrderLineId));
                var reserved = await (from returned in database.ReturnLines
                    join prior in database.ReturnRequests on returned.ReturnRequestId equals prior.Id
                    where returned.OrderLineId == line.Id && prior.Status != "Rejected"
                    select (int?)returned.Quantity).SumAsync(cancellationToken) ?? 0;
                Guard.Against(reserved + item.Quantity > line.Quantity, "RETURN_QUANTITY_EXCEEDED", "Số trả vượt số đã mua hoặc đã yêu cầu.", 409);
            }
            order.UpdatedAt = clock.GetUtcNow().UtcDateTime; // Serialize competing requests on the same order.
            var result = new ReturnRequest { OrderId = order.Id, UserId = actor.UserId, Reason = Guard.Text(request.Reason, "Lý do", 1000) };
            database.ReturnRequests.Add(result);
            foreach (var item in request.Lines)
                database.ReturnLines.Add(new ReturnLine { ReturnRequestId = result.Id, OrderLineId = item.OrderLineId, Quantity = item.Quantity });
            operations.RecordAudit("ReturnRequested", result, result.Reason);
            return result;
        }, cancellationToken);

    public async Task<ReturnRequest> DecideAsync(Guid id, ReturnDecision request, CancellationToken cancellationToken)
    {
        var returned = Guard.Found(await database.ReturnRequests.FindAsync([id], cancellationToken));
        Guard.Version(returned, request.Version);
        Guard.Against(returned.Status != "Requested", "INVALID_TRANSITION", "Yêu cầu đã được xử lý.", 409);
        returned.Status = request.Approve ? "Approved" : "Rejected";
        returned.ApprovedBy = actor.UserId;
        returned.DecisionReason = Guard.Text(request.Reason, "Lý do", 1000);
        operations.RecordAudit("Return" + returned.Status, returned, returned.DecisionReason);
        operations.NotifyUser(returned.UserId, request.Approve ? "Yêu cầu trả hàng đã được duyệt" : "Yêu cầu trả hàng bị từ chối", "/returns/" + id);
        await database.SaveChangesAsync(cancellationToken);
        return returned;
    }

    public Task<ReturnRequest> ReceiveAsync(Guid id, ReturnReceipt request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("return-receive", key, new { id, request }, async () =>
        {
            var returned = Guard.Found(await database.ReturnRequests.FindAsync([id], cancellationToken));
            Guard.Version(returned, request.Version);
            Guard.Against(returned.Status != "Approved", "INVALID_TRANSITION", "Chỉ nhận hàng đã được duyệt.", 409);
            returned.ReceiptEvidence = Guard.Text(request.Evidence, "Chứng từ kiểm kho", 1000);
            var lines = await database.ReturnLines.Where(x => x.ReturnRequestId == id).ToListAsync(cancellationToken);
            Guard.Against(request.Lines.Length != lines.Count || request.Lines.Select(x => x.OrderLineId).Distinct().Count() != lines.Count,
                "INVALID_LINES", "Phải kiểm kho từng dòng hàng.");
            var order = Guard.Found(await database.Orders.FindAsync([returned.OrderId], cancellationToken));
            var sold = await database.OrderLines.Where(x => x.OrderId == order.Id).ToListAsync(cancellationToken);
            long refundAmount = 0;
            foreach (var line in lines.OrderBy(x => x.OrderLineId))
            {
                var receipt = Guard.Found(request.Lines.SingleOrDefault(x => x.OrderLineId == line.OrderLineId));
                Guard.Against(receipt.RestockQuantity < 0 || receipt.RestockQuantity > line.Quantity, "INVALID_QUANTITY", "Số nhập lại không hợp lệ.");
                var sale = sold.Single(x => x.Id == line.OrderLineId);
                // Discount is allocated proportionally; shipping is excluded and rounding never exceeds the collected amount.
                refundAmount += order.Subtotal == 0 ? 0 : (long)decimal.Floor((decimal)sale.UnitPrice * line.Quantity * (order.Subtotal - order.Discount) / order.Subtotal);
                if (receipt.RestockQuantity > 0)
                {
                    var product = Guard.Found(await database.Products.FindAsync([sale.ProductId], cancellationToken));
                    var tracked = await database.StockBatches.AnyAsync(x => x.ProductId == product.Id, cancellationToken);
                    if (tracked)
                    {
                        var batch = Guard.Found(await database.StockBatches.SingleOrDefaultAsync(x => x.Id == receipt.StockBatchId && x.ProductId == product.Id, cancellationToken));
                        Guard.Against(batch.Quarantined || batch.ExpiresOn <= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime),
                            "INVALID_BATCH", "Không nhập lại hàng bán vào lô hết hạn/cách ly.");
                        batch.Quantity += receipt.RestockQuantity;
                    }
                    product.OnHand += receipt.RestockQuantity;
                    line.RestockedQuantity = receipt.RestockQuantity;
                    database.StockMovements.Add(new StockMovement { ProductId = product.Id, ReferenceId = order.Id, ActorId = actor.UserId, Quantity = receipt.RestockQuantity, Reason = "CustomerReturn" });
                }
            }
            var payment = await database.Payments.Where(x => x.OrderId == order.Id && (x.Status == PaymentStatus.Paid || x.Status == PaymentStatus.PartiallyRefunded)).SingleOrDefaultAsync(cancellationToken);
            if (payment != null && refundAmount > 0)
            {
                var committedRefunds = await database.Refunds.Where(x => x.PaymentId == payment.Id && x.Status != RefundStatus.Rejected && x.Status != RefundStatus.Failed)
                    .SumAsync(x => (long?)x.Amount, cancellationToken) ?? 0;
                Guard.Against(committedRefunds + refundAmount > payment.Amount, "REFUND_EXCEEDED", "Tổng hoàn vượt số đã thu.", 409);
                payment.UpdatedAt = clock.GetUtcNow().UtcDateTime;
                var refund = new Refund { PaymentId = payment.Id, RequestedBy = returned.UserId, Amount = refundAmount, Reason = "Return " + returned.Id };
                database.Refunds.Add(refund);
                returned.RefundId = refund.Id;
                returned.RefundAmount = refundAmount;
            }
            returned.Status = "Received";
            operations.RecordAudit("ReturnReceived", returned, returned.ReceiptEvidence);
            operations.NotifyUser(returned.UserId, "Đã nhận hàng trả; hoàn tiền được xử lý riêng", "/returns/" + id);
            return returned;
        }, cancellationToken);
}


