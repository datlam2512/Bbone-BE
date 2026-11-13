using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bbone.Application;

public interface IBboneDb
{
    DbSet<ChannelDelivery> ChannelDeliveries { get; }
    DbSet<ExternalIdentity> ExternalIdentities { get; }
    DbSet<ExternalChallenge> ExternalChallenges { get; }
    DbSet<PrivateAttachment> PrivateAttachments { get; }
    DbSet<PublicImage> PublicImages { get; }
    DbSet<User> Users { get; }

    DbSet<UserRole> UserRoles { get; }

    DbSet<Session> Sessions { get; }

    DbSet<IdentityToken> IdentityTokens { get; }

    DbSet<ClinicGrant> ClinicGrants { get; }

    DbSet<Consent> Consents { get; }

    DbSet<Address> Addresses { get; }

    DbSet<DataRequest> DataRequests { get; }

    DbSet<ClinicProfile> ClinicProfiles { get; }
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
    DbSet<SymptomCheckRecord> SymptomCheckRecords { get; }

    DbSet<Encounter> Encounters { get; }

    DbSet<ClinicalRecord> ClinicalRecords { get; }

    DbSet<Favorite> Favorites { get; }

    DbSet<Review> Reviews { get; }

    DbSet<Notification> Notifications { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    DbSet<AuditEvent> AuditEvents { get; }

    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    DbSet<BusinessSetting> BusinessSettings { get; }
    DbSet<DirectoryProduct> DirectoryProducts { get; }
    DbSet<DirectoryClinic> DirectoryClinics { get; }

    DbSet<ClinicClosure> ClinicClosures { get; }
    DbSet<WorkingSchedule> WorkingSchedules { get; }
    DbSet<HomeSection> HomeSections { get; }
    DbSet<MobilePolicy> MobilePolicies { get; }
    DbSet<DeviceRegistration> DeviceRegistrations { get; }
    DbSet<NotificationPreference> NotificationPreferences { get; }
    DbSet<ReturnRequest> ReturnRequests { get; }
    DbSet<ReturnLine> ReturnLines { get; }
    DbSet<ArticleRevision> ArticleRevisions { get; }
    DbSet<ContactChange> ContactChanges { get; }
    DbSet<SelfReportedHealth> SelfReportedHealthRecords { get; }
    DbSet<StockBatch> StockBatches { get; }
    DbSet<BatchAllocation> BatchAllocations { get; }

    DbSet<Medication> Medications { get; }
    DbSet<Prescription> Prescriptions { get; }
    DbSet<PrescriptionRevocation> PrescriptionRevocations { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}






