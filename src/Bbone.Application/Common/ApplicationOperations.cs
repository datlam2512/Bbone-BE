using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;
/// <summary>Common transaction-side effects, kept in the same database as the business change.</summary>
public sealed class ApplicationOperations(IBboneDb database, IActor actor, ISecretCipher cipher)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void RecordAudit(string action, Entity entity, string reason = "", object? before = null, object? after = null)
    {
        database.AuditEvents.Add(new AuditEvent
            {
                BeforeJson = before == null ? "{}" : JsonSerializer.Serialize(before, JsonOptions),
                AfterJson = after == null ? "{}" : JsonSerializer.Serialize(after, JsonOptions),
                ActorId = actor.UserId == Guid.Empty ? null : actor.UserId,
                Action = action,
                EntityId = entity.Id,
                EntityType = entity.GetType().Name,
                Reason = Guard.Text(reason, "Lý do", 1000, false),
                CorrelationId = actor.CorrelationId
            });
    }

    public void NotifyUser(Guid userId, string title, string link)
    {
        var notification = new Notification
        {
            UserId = userId,
            EventKey = Guid.NewGuid().ToString("N"),
            Title = title,
            Link = link
        };
        database.Notifications.Add(notification);
        database.OutboxMessages.Add(new OutboxMessage
            {
                Kind = "Notification",
                Payload = JsonSerializer.Serialize(new
                    {
                        notificationId = notification.Id,
                        userId,
                        title,
                        link
                    }, JsonOptions)
            });
    }

    public void QueueIdentityMessage(Guid userId, string purpose, string token)
    {
        database.OutboxMessages.Add(new OutboxMessage
            {
                Kind = "Identity",
                Payload = cipher.Protect(JsonSerializer.Serialize(new
                    {
                        userId,
                        purpose,
                        token
                    }, JsonOptions))
            });
    }

    /// <summary>
    /// Retries with the same user/scope/key replay the stored response. A key cannot be reused
    /// for different input. Serializable isolation and unique constraints handle concurrent requests.
    /// </summary>

    public async Task<T> ExecuteOnceAsync<T>(string scope, string key, object request, Func<Task<T>> work, CancellationToken cancellationToken)
    {
        key = Guard.Text(key, "Idempotency-Key", 128);
        var requestJson = JsonSerializer.Serialize(request, JsonOptions);
        var requestHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(requestJson)));
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var previous = await database.IdempotencyRecords.SingleOrDefaultAsync(record => record.UserId == actor.UserId && record.Scope == scope && record.Key == key, cancellationToken);
        if (previous is not null)
        {
            Guard.Against(previous.RequestHash != requestHash, "IDEMPOTENCY_CONFLICT", "Khóa đã được dùng cho nội dung khác.", 409);
            return JsonSerializer.Deserialize<T>(previous.ResponseJson, JsonOptions)!;
        }

        var result = await work();
        // First save assigns the new concurrency version. Snapshot only after this point so
        // the first response and a replay return the same version. Both saves share one transaction.
        await database.SaveChangesAsync(cancellationToken);
        database.IdempotencyRecords.Add(new IdempotencyRecord
            {
                UserId = actor.UserId,
                Scope = scope,
                Key = key,
                RequestHash = requestHash,
                ResponseJson = JsonSerializer.Serialize(result, JsonOptions)
            });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}

