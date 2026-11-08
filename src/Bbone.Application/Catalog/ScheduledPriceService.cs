using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record ScheduledPriceInput(Guid Version, long Price, DateTime EffectiveAt, string Reason);
public sealed record ScheduledPrice(Guid ProductId, long PreviousPrice, long Price, DateTime EffectiveAt);

public sealed class ScheduledPriceService(IBboneDb database, ApplicationOperations operations, TimeProvider clock)
{
    public async Task<BusinessSetting> ScheduleAsync(Guid id, ScheduledPriceInput request, CancellationToken cancellationToken)
    {
        RequestDates.RequireUtc(request.EffectiveAt);
        Guard.Money(request.Price);
        Guard.Against(request.EffectiveAt <= clock.GetUtcNow().UtcDateTime, "INVALID_EFFECTIVE_DATE", "Ngày hiệu lực phải trong tương lai.");
        var product = Guard.Found(await database.Products.FindAsync([id], cancellationToken));
        Guard.Version(product, request.Version);
        var setting = new BusinessSetting { Key = "Price:Pending:" + request.EffectiveAt.ToString("yyyyMMddHHmmss") + ":" + Guid.NewGuid().ToString("N"),
            Value = JsonSerializer.Serialize(new ScheduledPrice(id, product.Price, request.Price, request.EffectiveAt)),
            Reason = Guard.Text(request.Reason, "Lý do đổi giá", 1000) };
        database.BusinessSettings.Add(setting);
        operations.RecordAudit("PriceScheduled", product, setting.Value);
        await database.SaveChangesAsync(cancellationToken);
        return setting;
    }

    public static async Task ApplyDueAsync(IBboneDb database, DateTime now, CancellationToken cancellationToken)
    {
        // Effective time is also indexed in the JSON payload; bounded scheduling volume is intentional for this modular monolith.
        var pending = await database.BusinessSettings.Where(x => x.Key.StartsWith("Price:Pending:")).OrderBy(x => x.Key).Take(1000).ToListAsync(cancellationToken);
        foreach (var setting in pending)
        {
            var change = JsonSerializer.Deserialize<ScheduledPrice>(setting.Value)!;
            if (change.EffectiveAt > now) continue;
            var product = Guard.Found(await database.Products.FindAsync([change.ProductId], cancellationToken));
            var apply = product.Price == change.PreviousPrice;
            setting.Key = setting.Key.Replace("Price:Pending:", apply ? "Price:Applied:" : "Price:NeedsReview:", StringComparison.Ordinal);
            if (apply) product.Price = change.Price;
            database.AuditEvents.Add(new AuditEvent { EntityId = product.Id, EntityType = "Product",
                Action = apply ? "ScheduledPriceApplied" : "ScheduledPriceNeedsReview", Reason = setting.Value });
        }
        await database.SaveChangesAsync(cancellationToken);
    }
}

