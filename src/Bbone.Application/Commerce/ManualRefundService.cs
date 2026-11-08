using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record ManualRefundInput(Guid Version, string EvidenceReference);
public sealed class ManualRefundService(IBboneDb database, IActor actor, ApplicationOperations operations, TimeProvider clock)
{
    public Task<Refund> CompleteAsync(Guid id, ManualRefundInput request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("manual-cod-refund", key, new { id, request }, async () =>
        {
            var refund = Guard.Found(await database.Refunds.FindAsync([id], cancellationToken));
            Guard.Version(refund, request.Version);
            Guard.Against(refund.Status != RefundStatus.Requested || refund.RequestedBy == actor.UserId,
                "INVALID_REFUND_APPROVAL", "Cần người khác xác nhận yêu cầu đang chờ.", 409);
            var payment = Guard.Found(await database.Payments.FindAsync([refund.PaymentId], cancellationToken));
            Guard.Against(payment.Provider != "COD" || payment.Status is not (PaymentStatus.Paid or PaymentStatus.PartiallyRefunded),
                "MANUAL_REFUND_UNAVAILABLE", "Chỉ ghi nhận hoàn thủ công COD đã thu.", 409);
            var prior = await database.Refunds.Where(x => x.PaymentId == payment.Id && x.Id != id && x.Status == RefundStatus.Succeeded)
                .SumAsync(x => (long?)x.Amount, cancellationToken) ?? 0;
            Guard.Against(prior + refund.Amount > payment.Amount, "REFUND_LIMIT", "Vượt số đã thu.", 409);
            refund.ProviderReference = "MANUAL:" + Guard.Text(request.EvidenceReference, "Chứng từ thực chi", 500);
            refund.Status = RefundStatus.Succeeded;
            refund.SucceededAt = clock.GetUtcNow().UtcDateTime;
            refund.ApprovedBy = actor.UserId;
            payment.Status = prior + refund.Amount == payment.Amount ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
            var order = Guard.Found(await database.Orders.FindAsync([payment.OrderId], cancellationToken));
            order.PaymentStatus = payment.Status;
            operations.RecordAudit("CodRefundEvidenceRecorded", refund, request.EvidenceReference);
            operations.NotifyUser(order.UserId, "Kết quả hoàn tiền đã cập nhật", "/orders/" + order.Id);
            return refund;
        }, cancellationToken);
}
