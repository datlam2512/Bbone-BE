using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bbone.Application;

public interface IBboneDb
{
    DbSet<User> Users { get; }

    DbSet<UserRole> UserRoles { get; }

    DbSet<Session> Sessions { get; }

    DbSet<IdentityToken> IdentityTokens { get; }

    DbSet<ClinicGrant> ClinicGrants { get; }

    DbSet<Consent> Consents { get; }

    DbSet<Address> Addresses { get; }

    DbSet<DataRequest> DataRequests { get; }

    DbSet<Clinic> Clinics { get; }

    DbSet<ClinicService> ClinicServices { get; }

    DbSet<Slot> Slots { get; }

    DbSet<BookingHold> BookingHolds { get; }

    DbSet<Appointment> Appointments { get; }

    DbSet<AppointmentEvent> AppointmentEvents { get; }

    DbSet<Product> Products { get; }

    DbSet<StockMovement> StockMovements { get; }

    DbSet<CartItem> CartItems { get; }

    DbSet<Coupon> Coupons { get; }

    DbSet<Order> Orders { get; }

    DbSet<OrderLine> OrderLines { get; }

    DbSet<Payment> Payments { get; }

    DbSet<Refund> Refunds { get; }

    DbSet<Shipment> Shipments { get; }

    DbSet<ShipmentEvent> ShipmentEvents { get; }

    DbSet<Article> Articles { get; }

    DbSet<ScreeningDefinition> ScreeningDefinitions { get; }

    DbSet<ScreeningResult> ScreeningResults { get; }

    DbSet<Encounter> Encounters { get; }

    DbSet<ClinicalRecord> ClinicalRecords { get; }

    DbSet<Favorite> Favorites { get; }

    DbSet<Review> Reviews { get; }

    DbSet<Notification> Notifications { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    DbSet<AuditEvent> AuditEvents { get; }

    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    DbSet<BusinessSetting> BusinessSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
