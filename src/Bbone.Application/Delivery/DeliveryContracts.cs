using Bbone.Domain;

namespace Bbone.Application;

public sealed record ShipmentInput(Guid OrderId, string Carrier, string TrackingCode, DateTime? Eta, Guid? ReplacesShipmentId);
public sealed record DeliveryChange(
    Guid Version,
    ShipmentStatus Status,
    string Reason,
    string EvidenceReference,
    DateTime OccurredAt,
    DateTime? Eta
);
public sealed record CarrierEvent(
    string EventId,
    Guid ShipmentId,
    ShipmentStatus Status,
    string Reason,
    string EvidenceReference,
    DateTime OccurredAt
);
