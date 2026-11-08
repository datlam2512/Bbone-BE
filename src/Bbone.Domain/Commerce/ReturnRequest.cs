namespace Bbone.Domain;

public sealed class ReturnRequest : Entity
{
    public Guid OrderId { get; set; }
    public Guid UserId { get; set; }
    public string Status { get; set; } = "Requested";
    public string Reason { get; set; } = "";
    public string DecisionReason { get; set; } = "";
    public string ReceiptEvidence { get; set; } = "";
    public Guid? RefundId { get; set; }
    public long RefundAmount { get; set; }
    public Guid? ApprovedBy { get; set; }
}
