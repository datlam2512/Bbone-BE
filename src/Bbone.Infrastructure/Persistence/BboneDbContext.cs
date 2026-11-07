using System.Data;
using Bbone.Domain;
using Bbone.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Bbone.Infrastructure.Persistence.Configuration;

namespace Bbone.Infrastructure.Persistence;

public sealed class BboneDbContext(DbContextOptions<BboneDbContext> options) : DbContext(options), IBboneDb
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<IdentityToken> IdentityTokens => Set<IdentityToken>();
    public DbSet<ClinicGrant> ClinicGrants => Set<ClinicGrant>();
    public DbSet<Consent> Consents => Set<Consent>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<DataRequest> DataRequests => Set<DataRequest>();
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<Slot> Slots => Set<Slot>();
    public DbSet<BookingHold> BookingHolds => Set<BookingHold>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentEvent> AppointmentEvents => Set<AppointmentEvent>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentEvent> ShipmentEvents => Set<ShipmentEvent>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<ScreeningDefinition> ScreeningDefinitions => Set<ScreeningDefinition>();
    public DbSet<ScreeningResult> ScreeningResults => Set<ScreeningResult>();
    public DbSet<Encounter> Encounters => Set<Encounter>();
    public DbSet<ClinicalRecord> ClinicalRecords => Set<ClinicalRecord>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<BusinessSetting> BusinessSettings => Set<BusinessSetting>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        BboneModelConfiguration.Configure(m);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var e in ChangeTracker.Entries<Entity>().Where(x => x.State == EntityState.Modified))
        {
            if (e.Entity is AuditEvent)
            {
                throw new BusinessException("AUDIT_IMMUTABLE", "Nhật ký không được sửa.", 409);
            }

            if (e.Entity is ClinicalRecord && e.OriginalValues.GetValue<DateTime?>(nameof(ClinicalRecord.SignedAt)) != null)
            {
                throw new BusinessException("SIGNED_IMMUTABLE", "Hồ sơ đã chốt không được ghi đè.", 409);
            }

            e.Entity.Version = Guid.NewGuid();
            e.Entity.UpdatedAt = DateTime.UtcNow;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
