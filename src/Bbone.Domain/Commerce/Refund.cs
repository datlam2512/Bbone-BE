namespace Bbone.Domain;

public sealed class Refund : Entity
{
    public DateTime? SucceededAt { get; set; }
    public Guid PaymentId { get; set; }
    public Guid RequestedBy { get; set; }
    public Guid? ApprovedBy { get; set; }
    public long Amount { get; set; }
    public string Reason { get; set; } = "";
    public RefundStatus Status { get; set; } = RefundStatus.Requested;
    public string ProviderReference { get; set; } = "";
}

