namespace Bbone.Domain;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public sealed class User : Entity
{
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Customer;
    public bool Verified { get; set; }
    public bool Active { get; set; } = true;
    public int FailedLogins { get; set; }
    public DateTime? LockedUntil { get; set; }
}
public static class Roles
{
    public const string Customer = "Customer", Admin = "Admin", Receptionist = "Receptionist", Doctor = "Doctor", ClinicManager = "ClinicManager", Commerce = "Commerce", Finance = "Finance", Editor = "Editor", Reviewer = "Reviewer";
    public static readonly string[] All = [Customer, Admin, Receptionist, Doctor, ClinicManager, Commerce, Finance, Editor, Reviewer];
}
public sealed class Session : Entity { public Guid UserId { get; set; } public string RefreshHash { get; set; } = ""; public DateTime ExpiresAt { get; set; } public DateTime? RevokedAt { get; set; } }
public sealed class IdentityToken : Entity { public Guid UserId { get; set; } public string Purpose { get; set; } = ""; public string TokenHash { get; set; } = ""; public DateTime ExpiresAt { get; set; } public DateTime? UsedAt { get; set; } }
public sealed class ClinicGrant : Entity { public Guid UserId { get; set; } public Guid ClinicId { get; set; } }
public sealed class Consent : Entity { public Guid UserId { get; set; } public string Purpose { get; set; } = ""; public string PolicyVersion { get; set; } = ""; public bool Granted { get; set; } }
public sealed class Address : Entity { public Guid UserId { get; set; } public string Recipient { get; set; } = ""; public string Phone { get; set; } = ""; public string FullAddress { get; set; } = ""; public bool IsDefault { get; set; } }
public sealed class DataRequest : Entity { public Guid UserId { get; set; } public string Kind { get; set; } = ""; public string Status { get; set; } = "Requested"; public string Note { get; set; } = ""; public Guid? AssignedTo { get; set; } }
public sealed class Clinic : Entity { public string Name { get; set; } = ""; public string Address { get; set; } = ""; public string Phone { get; set; } = ""; public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh"; public double Latitude { get; set; } public double Longitude { get; set; } public bool Active { get; set; } = true; }
public sealed class ClinicService : Entity { public Guid ClinicId { get; set; } public string Name { get; set; } = ""; public long Price { get; set; } public int DurationMinutes { get; set; } = 30; public bool Active { get; set; } = true; }
public sealed class Slot : Entity { public Guid ClinicId { get; set; } public Guid ServiceId { get; set; } public Guid DoctorId { get; set; } public DateTime StartsAt { get; set; } public DateTime EndsAt { get; set; } public int Capacity { get; set; } = 1; public int Reserved { get; set; } public bool Active { get; set; } = true; }
public sealed class BookingHold : Entity { public Guid UserId { get; set; } public Guid SlotId { get; set; } public DateTime ExpiresAt { get; set; } public bool Released { get; set; } public bool Converted { get; set; } }
public enum AppointmentStatus { Confirmed, CheckedIn, InProgress, Completed, Cancelled, NoShow }
public sealed class Appointment : Entity { public string Code { get; set; } = ""; public Guid UserId { get; set; } public Guid ClinicId { get; set; } public Guid SlotId { get; set; } public Guid DoctorId { get; set; } public string PatientName { get; set; } = ""; public string Phone { get; set; } = ""; public string Note { get; set; } = ""; public string ServiceName { get; set; } = ""; public string ClinicAddress { get; set; } = ""; public long Price { get; set; } public DateTime StartsAt { get; set; } public DateTime EndsAt { get; set; } public AppointmentStatus Status { get; set; } = AppointmentStatus.Confirmed; public string PolicyVersion { get; set; } = "booking-v1"; public DateTime? CompletedAt { get; set; } }
public sealed class AppointmentEvent : Entity { public Guid AppointmentId { get; set; } public Guid ActorId { get; set; } public string Action { get; set; } = ""; public string Reason { get; set; } = ""; }
public sealed class Product : Entity { public string Sku { get; set; } = ""; public string Name { get; set; } = ""; public string Category { get; set; } = ""; public string Brand { get; set; } = ""; public string Description { get; set; } = ""; public string ImageUrl { get; set; } = ""; public long Price { get; set; } public int OnHand { get; set; } public int Reserved { get; set; } public bool Published { get; set; } public bool Active { get; set; } = true; }
public sealed class StockMovement : Entity { public Guid ProductId { get; set; } public Guid ActorId { get; set; } public int Quantity { get; set; } public string Reason { get; set; } = ""; public Guid? ReferenceId { get; set; } }
public sealed class CartItem : Entity { public Guid UserId { get; set; } public Guid ProductId { get; set; } public int Quantity { get; set; } }
public sealed class Coupon : Entity { public string Code { get; set; } = ""; public long Discount { get; set; } public long MinimumSubtotal { get; set; } public int Limit { get; set; } public int Used { get; set; } public DateTime ExpiresAt { get; set; } public bool Active { get; set; } = true; }
public enum OrderStatus { PendingPayment, Confirmed, Processing, Shipped, Delivered, Completed, Cancelled }
public enum PaymentStatus { Unpaid, Pending, Paid, Failed, Expired, PartiallyRefunded, Refunded }
public sealed class Order : Entity { public string Code { get; set; } = ""; public Guid UserId { get; set; } public string Recipient { get; set; } = ""; public string Phone { get; set; } = ""; public string Address { get; set; } = ""; public long Subtotal { get; set; } public long Discount { get; set; } public long ShippingFee { get; set; } public long Total { get; set; } public string Method { get; set; } = "COD"; public OrderStatus Status { get; set; } public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid; public DateTime? ExpiresAt { get; set; } public bool InventoryReleased { get; set; } public bool InventoryCommitted { get; set; } public Guid? CouponId { get; set; } public string PolicyVersion { get; set; } = "commerce-v1"; }
public sealed class OrderLine : Entity { public Guid OrderId { get; set; } public Guid ProductId { get; set; } public string Sku { get; set; } = ""; public string Name { get; set; } = ""; public long UnitPrice { get; set; } public int Quantity { get; set; } }
public sealed class Payment : Entity { public Guid OrderId { get; set; } public string ProviderReference { get; set; } = ""; public string Provider { get; set; } = ""; public long Amount { get; set; } public string Currency { get; set; } = "VND"; public PaymentStatus Status { get; set; } = PaymentStatus.Pending; public string CheckoutUrl { get; set; } = ""; }
public enum RefundStatus { Requested, Approved, Processing, Succeeded, Rejected, Failed }
public sealed class Refund : Entity { public Guid PaymentId { get; set; } public Guid RequestedBy { get; set; } public Guid? ApprovedBy { get; set; } public long Amount { get; set; } public string Reason { get; set; } = ""; public RefundStatus Status { get; set; } = RefundStatus.Requested; public string ProviderReference { get; set; } = ""; }
public enum ShipmentStatus { NotReady, Ready, HandedOver, InTransit, OutForDelivery, Delivered, DeliveryFailed, Returning, Returned, Cancelled }
public sealed class Shipment : Entity { public Guid OrderId { get; set; } public string Carrier { get; set; } = ""; public string TrackingCode { get; set; } = ""; public ShipmentStatus Status { get; set; } public DateTime? Eta { get; set; } public DateTime? HandedOverAt { get; set; } public DateTime? DeliveredAt { get; set; } public int Attempts { get; set; } public string FailureReason { get; set; } = ""; public Guid? AssigneeId { get; set; } public Guid? ReplacesShipmentId { get; set; } public bool Terminal { get; set; } public bool InventoryRestocked { get; set; } }
public sealed class ShipmentEvent : Entity { public Guid ShipmentId { get; set; } public Guid? ActorId { get; set; } public string Source { get; set; } = ""; public string ExternalEventId { get; set; } = ""; public string RawStatus { get; set; } = ""; public ShipmentStatus Before { get; set; } public ShipmentStatus After { get; set; } public DateTime OccurredAt { get; set; } public string Reason { get; set; } = ""; public string EvidenceReference { get; set; } = ""; public bool Applied { get; set; } = true; public bool NeedsReview { get; set; } public Guid? CorrectionOf { get; set; } }
public sealed class Article : Entity { public string Title { get; set; } = ""; public string Slug { get; set; } = ""; public string Category { get; set; } = ""; public string Content { get; set; } = ""; public Guid AuthorId { get; set; } public Guid? ApprovedBy { get; set; } public bool RequiresMedicalReview { get; set; } = true; public bool Published { get; set; } }
public sealed class ScreeningDefinition : Entity { public string Region { get; set; } = ""; public string Label { get; set; } = ""; public string QuestionsJson { get; set; } = "[]"; public string RulesJson { get; set; } = "[]"; public string Advice { get; set; } = ""; public int Revision { get; set; } = 1; public Guid AuthorId { get; set; } public Guid? ApprovedBy { get; set; } public bool Published { get; set; } }
public sealed class ScreeningResult : Entity { public Guid UserId { get; set; } public Guid DefinitionId { get; set; } public int Revision { get; set; } public string Region { get; set; } = ""; public string AnswersJson { get; set; } = "{}"; public string Level { get; set; } = ""; public string AdviceSnapshot { get; set; } = ""; public bool SharedWithDoctor { get; set; } }
public sealed class Encounter : Entity { public Guid AppointmentId { get; set; } public Guid PatientId { get; set; } public Guid ClinicId { get; set; } public Guid DoctorId { get; set; } }
public sealed class ClinicalRecord : Entity { public Guid EncounterId { get; set; } public Guid AuthorId { get; set; } public string Notes { get; set; } = ""; public string Diagnosis { get; set; } = ""; public string PrescriptionJson { get; set; } = "[]"; public DateTime? SignedAt { get; set; } public bool PublishedToPatient { get; set; } public Guid? AmendmentOf { get; set; } public string AmendmentReason { get; set; } = ""; }
public sealed class Favorite : Entity { public Guid UserId { get; set; } public string Kind { get; set; } = ""; public Guid TargetId { get; set; } }
public sealed class Review : Entity { public Guid UserId { get; set; } public string Kind { get; set; } = ""; public Guid TargetId { get; set; } public Guid EligibilityId { get; set; } public int Rating { get; set; } public string Comment { get; set; } = ""; public bool Published { get; set; } }
public sealed class Notification : Entity { public Guid UserId { get; set; } public string EventKey { get; set; } = ""; public string Title { get; set; } = ""; public string Link { get; set; } = ""; public DateTime? ReadAt { get; set; } }
public sealed class OutboxMessage : Entity { public string Kind { get; set; } = ""; public string Payload { get; set; } = "{}"; public string Status { get; set; } = "Pending"; public int Attempts { get; set; } public DateTime? NextAttemptAt { get; set; } public DateTime? ProcessedAt { get; set; } public string LastError { get; set; } = ""; }
public sealed class AuditEvent : Entity { public Guid? ActorId { get; set; } public string Action { get; set; } = ""; public string EntityType { get; set; } = ""; public Guid EntityId { get; set; } public string Reason { get; set; } = ""; public string CorrelationId { get; set; } = ""; }
public sealed class IdempotencyRecord : Entity { public Guid UserId { get; set; } public string Scope { get; set; } = ""; public string Key { get; set; } = ""; public string RequestHash { get; set; } = ""; public string ResponseJson { get; set; } = ""; }
public sealed class BusinessSetting : Entity { public string Key { get; set; } = ""; public string Value { get; set; } = ""; public string Reason { get; set; } = ""; }
