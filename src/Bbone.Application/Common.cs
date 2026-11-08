using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
namespace Bbone.Application;

public sealed record PageRequest(int Page = 1, int Size = 20)
{
    public int Offset => (Math.Clamp(Page, 1, 10000) - 1) * Limit;
    public int Limit => Math.Clamp(Size, 1, 100);
}
public sealed record Paged<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);
public static class Queries
{
    public static async Task<Paged<T>> PageAsync<T>(this IQueryable<T> q, PageRequest p, CancellationToken ct) => new(await q.Skip(p.Offset).Take(p.Limit).ToListAsync(ct), await q.CountAsync(ct), Math.Clamp(p.Page, 1, 10000), p.Limit);
    public static DateTime Utc(DateTime value) { Guard.Against(value.Kind != DateTimeKind.Utc, "UTC_REQUIRED", "Thời điểm phải có múi giờ UTC (hậu tố Z)."); return value; }
}
public sealed class Operations(IBboneDb db, IActor actor)
{
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public void Audit(string action, Entity entity, string reason = "") => db.AuditEvents.Add(new AuditEvent { ActorId = actor.UserId == Guid.Empty ? null : actor.UserId, Action = action, EntityId = entity.Id, EntityType = entity.GetType().Name, Reason = Guard.Text(reason, "Lý do", 1000, false), CorrelationId = actor.CorrelationId });
    public void Notify(Guid userId, string title, string link)
    {
        var n = new Notification { UserId = userId, EventKey = Guid.NewGuid().ToString("N"), Title = title, Link = link }; db.Notifications.Add(n);
        db.OutboxMessages.Add(new OutboxMessage { Kind = "Notification", Payload = JsonSerializer.Serialize(new { notificationId = n.Id, userId, title, link }, JsonOptions) });
    }
    public void QueueIdentity(Guid userId, string purpose, string token) => db.OutboxMessages.Add(new OutboxMessage { Kind = "Identity", Payload = JsonSerializer.Serialize(new { userId, purpose, token }, JsonOptions) });
    public async Task<T> OnceAsync<T>(string scope, string key, object request, Func<Task<T>> work, CancellationToken ct)
    {
        key = Guard.Text(key, "Idempotency-Key", 128);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request, JsonOptions))));
        await using var tx = await db.BeginTransactionAsync(ct);
        var old = await db.IdempotencyRecords.SingleOrDefaultAsync(x => x.UserId == actor.UserId && x.Scope == scope && x.Key == key, ct);
        if (old is not null) { Guard.Against(old.RequestHash != hash, "IDEMPOTENCY_CONFLICT", "Khóa đã được dùng cho nội dung khác.", 409); return JsonSerializer.Deserialize<T>(old.ResponseJson, JsonOptions)!; }
        var result = await work();
        db.IdempotencyRecords.Add(new IdempotencyRecord { UserId = actor.UserId, Scope = scope, Key = key, RequestHash = hash, ResponseJson = JsonSerializer.Serialize(result, JsonOptions) });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return result;
    }
}
