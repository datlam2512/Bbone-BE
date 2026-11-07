namespace Bbone.Domain;

public sealed class ShipmentEvent : Entity
{
    public Guid ShipmentId { get; set; }
    public Guid? ActorId { get; set; }
    public string Source { get; set; } = "";
    public string ExternalEventId { get; set; } = "";
    public string RawStatus { get; set; } = "";
    public ShipmentStatus Before { get; set; }
    public ShipmentStatus After { get; set; }
    public DateTime OccurredAt { get; set; }
    public string Reason { get; set; } = "";
    public string EvidenceReference { get; set; } = "";
    public bool Applied { get; set; } = true;
    public bool NeedsReview { get; set; }
    public Guid? CorrectionOf { get; set; }
}
