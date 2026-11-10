namespace Bbone.Domain;

public sealed class Payment : Entity
{
    public string BankEvidenceReference { get; set; } = "";
    public Guid? BankConfirmedBy { get; set; }
    public DateTime? PaidAt { get; set; }
    public bool IsSimulation { get; set; }
    public Guid OrderId { get; set; }
    public string ProviderReference { get; set; } = "";
    public string Provider { get; set; } = "";
    public long Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string CheckoutUrl { get; set; } = "";
}

