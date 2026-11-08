using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureOperations(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Favorite>().HasIndex(x => new
            {
                x.UserId,
                x.Kind,
                x.TargetId
            }).IsUnique();
        modelBuilder.Entity<Notification>().HasIndex(x => x.EventKey).IsUnique();
        modelBuilder.Entity<Notification>().HasIndex(x => new
            {
                x.UserId,
                x.CreatedAt
            });
        modelBuilder.Entity<OutboxMessage>().HasIndex(x => new
            {
                x.Status,
                x.NextAttemptAt
            });
        modelBuilder.Entity<OutboxMessage>().Property(x => x.Payload).HasMaxLength(200000);
        modelBuilder.Entity<AuditEvent>().HasIndex(x => new
            {
                x.EntityType,
                x.EntityId,
                x.CreatedAt
            });
        modelBuilder.Entity<IdempotencyRecord>().HasIndex(x => new
            {
                x.UserId,
                x.Scope,
                x.Key
            }).IsUnique();
        modelBuilder.Entity<IdempotencyRecord>().Property(x => x.ResponseJson).HasMaxLength(300000);
        modelBuilder.Entity<IdempotencyRecord>().Property(x => x.Key).HasMaxLength(128);
        modelBuilder.Entity<AuditEvent>().Property(x => x.BeforeJson).HasMaxLength(30000);
        modelBuilder.Entity<AuditEvent>().Property(x => x.AfterJson).HasMaxLength(30000);
        modelBuilder.Entity<BusinessSetting>().HasIndex(x => x.Key).IsUnique();
        modelBuilder.Entity<Favorite>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Notification>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

