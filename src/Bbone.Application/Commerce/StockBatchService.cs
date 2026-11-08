using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class StockBatchService(IBboneDb database, ApplicationOperations operations, TimeProvider clock)
{
    public Task<List<StockBatch>> ListAsync(Guid productId, CancellationToken cancellationToken) =>
        database.StockBatches.AsNoTracking().Where(x => x.ProductId == productId).OrderBy(x => x.ExpiresOn).ToListAsync(cancellationToken);

    public Task<StockBatch> ReceiveAsync(StockBatchInput request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("batch-receive", key, request, async () =>
        {
            Guard.Quantity(request.Quantity);
            Guard.Against(request.ExpiresOn <= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), "BATCH_EXPIRED", "Không nhận hàng bán đã hết hạn.");
            var product = Guard.Found(await database.Products.FindAsync([request.ProductId], cancellationToken));
            if (!await database.StockBatches.AnyAsync(x => x.ProductId == product.Id, cancellationToken))
                Guard.Against(product.OnHand != 0 || product.Reserved != 0, "BATCH_BASELINE_REQUIRED",
                    "Sản phẩm còn tồn không theo lô; cần kiểm kê về 0 trước khi bật theo lô.", 409);
            var batch = new StockBatch
            {
                ProductId = product.Id, LotNumber = Guard.Text(request.LotNumber, "Số lô", 100),
                ExpiresOn = request.ExpiresOn, Quantity = request.Quantity
            };
            database.StockBatches.Add(batch);
            product.OnHand += request.Quantity;
            database.StockMovements.Add(new StockMovement { ProductId = product.Id, Quantity = request.Quantity, Reason = "BatchReceipt" });
            operations.RecordAudit("StockBatchReceived", batch);
            return batch;
        }, cancellationToken);

    public async Task<StockBatch> QuarantineAsync(Guid id, QuarantineBatchRequest request, CancellationToken cancellationToken)
    {
        var batch = Guard.Found(await database.StockBatches.FindAsync([id], cancellationToken));
        Guard.Version(batch, request.Version);
        Guard.Against(batch.Reserved > 0, "BATCH_RESERVED", "Cần xử lý đơn đang giữ lô trước khi cách ly.", 409);
        batch.Quarantined = request.Quarantined;
        operations.RecordAudit("BatchQuarantineChanged", batch, Guard.Text(request.Reason, "Lý do", 1000));
        await database.SaveChangesAsync(cancellationToken);
        return batch;
    }

    public static Task<Dictionary<Guid, int>> AvailabilityAsync(IBboneDb database, Guid[] productIds, DateTime now, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(now);
        return database.StockBatches.AsNoTracking().Where(x => productIds.Contains(x.ProductId)).GroupBy(x => x.ProductId)
            .Select(group => new { ProductId = group.Key, Available = group.Sum(x => !x.Quarantined && x.ExpiresOn > today ? x.Quantity - x.Reserved : 0) })
            .ToDictionaryAsync(x => x.ProductId, x => x.Available, cancellationToken);
    }
    public static async Task ReserveAsync(IBboneDb database, Guid productId, Guid orderId, int quantity, DateTime now, CancellationToken cancellationToken)
    {
        if (!await database.StockBatches.AnyAsync(x => x.ProductId == productId, cancellationToken)) return;
        var today = DateOnly.FromDateTime(now);
        var batches = await database.StockBatches.Where(x => x.ProductId == productId && !x.Quarantined && x.ExpiresOn > today && x.Quantity > x.Reserved)
            .OrderBy(x => x.ExpiresOn).ThenBy(x => x.Id).ToListAsync(cancellationToken);
        Guard.Against(batches.Sum(x => x.Quantity - x.Reserved) < quantity, "INSUFFICIENT_VALID_BATCH_STOCK", "Không đủ lô còn hạn.", 409);
        foreach (var batch in batches)
        {
            var take = Math.Min(quantity, batch.Quantity - batch.Reserved);
            batch.Reserved += take;
            var allocation = await database.BatchAllocations.SingleOrDefaultAsync(x => x.OrderId == orderId && x.StockBatchId == batch.Id, cancellationToken);
            if (allocation == null) { allocation = new BatchAllocation { OrderId = orderId, StockBatchId = batch.Id }; database.BatchAllocations.Add(allocation); }
            Guard.Against(!allocation.Released && allocation.Quantity > 0, "BATCH_ALREADY_RESERVED", "Lô đang được giữ.", 409);
            allocation.Quantity = take;
            allocation.Released = false;
            allocation.Committed = false;
            allocation.Restocked = false;
            quantity -= take;
            if (quantity == 0) break;
        }
    }

    public static async Task RestoreAsync(IBboneDb database, Guid orderId, CancellationToken cancellationToken)
    {
        foreach (var allocation in await database.BatchAllocations.Where(x => x.OrderId == orderId && x.Committed && !x.Restocked).ToListAsync(cancellationToken))
        {
            var batch = Guard.Found(await database.StockBatches.FindAsync([allocation.StockBatchId], cancellationToken));
            Guard.Against(batch.Quarantined || batch.ExpiresOn <= DateOnly.FromDateTime(DateTime.UtcNow), "BATCH_EXPIRED", "Hàng hoàn thuộc lô hết hạn/cách ly; không nhập lại hàng bán.", 409);
            batch.Quantity += allocation.Quantity;
            allocation.Restocked = true;
        }
    }
    public static async Task FinalizeAsync(IBboneDb database, Guid orderId, bool dispatch, CancellationToken cancellationToken)
    {
        foreach (var allocation in await database.BatchAllocations.Where(x => x.OrderId == orderId && !x.Released).ToListAsync(cancellationToken))
        {
            var batch = Guard.Found(await database.StockBatches.FindAsync([allocation.StockBatchId], cancellationToken));
            if (dispatch)
                Guard.Against(batch.Quarantined || batch.ExpiresOn <= DateOnly.FromDateTime(DateTime.UtcNow), "BATCH_EXPIRED", "Lô đã hết hạn/cách ly; cần hủy và đặt lại.", 409);
            batch.Reserved -= allocation.Quantity;
            if (dispatch) { batch.Quantity -= allocation.Quantity; allocation.Committed = true; }
            allocation.Released = true;
        }
    }
}



