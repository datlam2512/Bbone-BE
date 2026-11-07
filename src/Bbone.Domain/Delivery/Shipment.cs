namespace Bbone.Domain;

public sealed class Shipment : Entity
{
    public Guid OrderId { get; set; }
    public string Carrier { get; set; } = "";
    public string TrackingCode { get; set; } = "";
    public ShipmentStatus Status { get; set; }
    public DateTime? Eta { get; set; }
    public DateTime? HandedOverAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public int Attempts { get; set; }
    public string FailureReason { get; set; } = "";
    public Guid? AssigneeId { get; set; }
    public Guid? ReplacesShipmentId { get; set; }
    public bool Terminal { get; set; }
    public string ReturnDisposition { get; set; } = "";
    public bool InventoryRestocked { get; set; }
}
