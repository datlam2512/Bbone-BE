using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureExtensions(ModelBuilder model)
    {
        Type[] types = [typeof(ClinicProfile), typeof(PrivateAttachment), typeof(Medication), typeof(Prescription), typeof(PrescriptionRevocation), typeof(ChannelDelivery), typeof(ExternalIdentity), typeof(ExternalChallenge), typeof(ClinicClosure), typeof(WorkingSchedule), typeof(HomeSection), typeof(MobilePolicy),
            typeof(DeviceRegistration), typeof(NotificationPreference), typeof(ReturnRequest), typeof(ReturnLine),
            typeof(ArticleRevision), typeof(ContactChange), typeof(SelfReportedHealth), typeof(StockBatch), typeof(BatchAllocation)];
        foreach (var type in types)
        {
            var entity = model.Entity(type);
            entity.HasKey(nameof(Entity.Id));
            entity.Property(nameof(Entity.Version)).IsConcurrencyToken();
            foreach (var property in entity.Metadata.GetProperties().Where(p => p.ClrType == typeof(string)))
                property.SetMaxLength(2000);
        }
        model.Entity<ExternalIdentity>().HasIndex(x => new { x.Provider, x.Subject }).IsUnique();
        model.Entity<ExternalIdentity>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ExternalChallenge>().HasIndex(x => x.NonceHash).IsUnique();
        model.Entity<ClinicClosure>().HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);

        model.Entity<ClinicClosure>().HasIndex(x => new { x.ClinicId, x.StartsAt, x.EndsAt });
        model.Entity<WorkingSchedule>().HasOne<ClinicService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<WorkingSchedule>().HasOne<User>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ChannelDelivery>().HasIndex(x => new { x.OutboxMessageId, x.Channel, x.RecipientHash }).IsUnique();
        model.Entity<Medication>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Prescription>().HasOne<ClinicalRecord>().WithMany().HasForeignKey(x => x.ClinicalRecordId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Prescription>().Property(x => x.ItemsJson).HasMaxLength(30000);
        model.Entity<Prescription>().Property(x => x.CanonicalPayload).HasMaxLength(50000);
        model.Entity<Prescription>().Property(x => x.Certificate).HasMaxLength(15000);
        model.Entity<PrescriptionRevocation>().HasOne<Prescription>().WithMany().HasForeignKey(x => x.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PrescriptionRevocation>().HasIndex(x => x.PrescriptionId).IsUnique();
        model.Entity<PrivateAttachment>().HasIndex(x => x.StorageKey).IsUnique();
        model.Entity<ClinicProfile>().HasIndex(x => x.ClinicId).IsUnique();
        model.Entity<ClinicProfile>().HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ClinicProfile>().Property(x => x.Introduction).HasMaxLength(10000);
        model.Entity<ClinicProfile>().Property(x => x.ImagesJson).HasMaxLength(15000);
        model.Entity<ClinicProfile>().Property(x => x.AmenitiesJson).HasMaxLength(10000);
        model.Entity<Refund>().HasIndex(x => x.ProviderReference).IsUnique().HasFilter("\"ProviderReference\" <> ''");
        model.Entity<MobilePolicy>().HasIndex(x => x.Platform).IsUnique();
        model.Entity<NotificationPreference>().HasIndex(x => x.UserId).IsUnique();
        model.Entity<NotificationPreference>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<DeviceRegistration>().HasIndex(x => x.TokenHash).IsUnique();
        model.Entity<DeviceRegistration>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<DeviceRegistration>().HasOne<Session>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ReturnRequest>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ReturnLine>().HasOne<ReturnRequest>().WithMany().HasForeignKey(x => x.ReturnRequestId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ReturnLine>().HasOne<OrderLine>().WithMany().HasForeignKey(x => x.OrderLineId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ReturnLine>().HasIndex(x => new { x.ReturnRequestId, x.OrderLineId }).IsUnique();
        model.Entity<ReturnLine>().ToTable(t => t.HasCheckConstraint("ck_return_quantity", "\"Quantity\" > 0 AND \"RestockedQuantity\" >= 0 AND \"RestockedQuantity\" <= \"Quantity\""));
        model.Entity<ArticleRevision>().HasOne<Article>().WithMany().HasForeignKey(x => x.ArticleId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ArticleRevision>().Property(x => x.Content).HasMaxLength(100000);
        model.Entity<ArticleRevision>().Property(x => x.ReferencesJson).HasMaxLength(30000);
        model.Entity<ContactChange>().HasIndex(x => x.TokenHash).IsUnique();
        model.Entity<ContactChange>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SelfReportedHealth>().HasIndex(x => x.UserId).IsUnique();
        model.Entity<SelfReportedHealth>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<StockBatch>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<StockBatch>().HasIndex(x => new { x.ProductId, x.LotNumber }).IsUnique();
        model.Entity<StockBatch>().ToTable(t => t.HasCheckConstraint("ck_batch_stock", "\"Quantity\" >= 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"Quantity\""));
        model.Entity<BatchAllocation>().HasOne<StockBatch>().WithMany().HasForeignKey(x => x.StockBatchId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<BatchAllocation>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<BatchAllocation>().HasIndex(x => new { x.StockBatchId, x.OrderId }).IsUnique();
    }
}





