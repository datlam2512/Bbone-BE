using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureConventions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PublicImage>().HasKey(x => x.Id);
        modelBuilder.Entity<PublicImage>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<PublicImage>().HasIndex(x => new { x.Bucket, x.ObjectPath }).IsUnique();
        modelBuilder.Entity<PublicImage>().HasIndex(x => new { x.Archived, x.CreatedAt });
        modelBuilder.Entity<PublicImage>().Property(x => x.Bucket).HasMaxLength(120);
        modelBuilder.Entity<PublicImage>().Property(x => x.ObjectPath).HasMaxLength(600);
        modelBuilder.Entity<PublicImage>().Property(x => x.Url).HasMaxLength(1200);
        modelBuilder.Entity<PublicImage>().Property(x => x.Kind).HasMaxLength(32);
        modelBuilder.Entity<PublicImage>().Property(x => x.ContentType).HasMaxLength(100);

        modelBuilder.Entity<User>().HasKey(x => x.Id);
        modelBuilder.Entity<User>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Session>().HasKey(x => x.Id);
        modelBuilder.Entity<Session>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<IdentityToken>().HasKey(x => x.Id);
        modelBuilder.Entity<IdentityToken>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<ClinicGrant>().HasKey(x => x.Id);
        modelBuilder.Entity<ClinicGrant>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Consent>().HasKey(x => x.Id);
        modelBuilder.Entity<Consent>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Address>().HasKey(x => x.Id);
        modelBuilder.Entity<Address>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<DataRequest>().HasKey(x => x.Id);
        modelBuilder.Entity<DataRequest>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Clinic>().HasKey(x => x.Id);
        modelBuilder.Entity<Clinic>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<ClinicService>().HasKey(x => x.Id);
        modelBuilder.Entity<ClinicService>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Slot>().HasKey(x => x.Id);
        modelBuilder.Entity<Slot>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<BookingHold>().HasKey(x => x.Id);
        modelBuilder.Entity<BookingHold>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Appointment>().HasKey(x => x.Id);
        modelBuilder.Entity<Appointment>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<AppointmentEvent>().HasKey(x => x.Id);
        modelBuilder.Entity<AppointmentEvent>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Product>().HasKey(x => x.Id);
        modelBuilder.Entity<Product>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<StockMovement>().HasKey(x => x.Id);
        modelBuilder.Entity<StockMovement>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<CartItem>().HasKey(x => x.Id);
        modelBuilder.Entity<CartItem>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Coupon>().HasKey(x => x.Id);
        modelBuilder.Entity<Coupon>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Order>().HasKey(x => x.Id);
        modelBuilder.Entity<Order>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<OrderLine>().HasKey(x => x.Id);
        modelBuilder.Entity<OrderLine>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Payment>().HasKey(x => x.Id);
        modelBuilder.Entity<Payment>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Refund>().HasKey(x => x.Id);
        modelBuilder.Entity<Refund>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Shipment>().HasKey(x => x.Id);
        modelBuilder.Entity<Shipment>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<ShipmentEvent>().HasKey(x => x.Id);
        modelBuilder.Entity<ShipmentEvent>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Article>().HasKey(x => x.Id);
        modelBuilder.Entity<Article>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<ScreeningDefinition>().HasKey(x => x.Id);
        modelBuilder.Entity<ScreeningDefinition>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<ScreeningResult>().HasKey(x => x.Id);
        modelBuilder.Entity<ScreeningResult>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Encounter>().HasKey(x => x.Id);
        modelBuilder.Entity<Encounter>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<ClinicalRecord>().HasKey(x => x.Id);
        modelBuilder.Entity<ClinicalRecord>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Favorite>().HasKey(x => x.Id);
        modelBuilder.Entity<Favorite>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Review>().HasKey(x => x.Id);
        modelBuilder.Entity<Review>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<Notification>().HasKey(x => x.Id);
        modelBuilder.Entity<Notification>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<OutboxMessage>().HasKey(x => x.Id);
        modelBuilder.Entity<OutboxMessage>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<AuditEvent>().HasKey(x => x.Id);
        modelBuilder.Entity<AuditEvent>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<IdempotencyRecord>().HasKey(x => x.Id);
        modelBuilder.Entity<IdempotencyRecord>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<BusinessSetting>().HasKey(x => x.Id);
        modelBuilder.Entity<BusinessSetting>().Property(x => x.Version).IsConcurrencyToken();
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var prop in entity.GetProperties())
            {
                if (prop.ClrType == typeof(string))
                {
                    prop.SetMaxLength(2000);
                }
            }
        }
    }
}
