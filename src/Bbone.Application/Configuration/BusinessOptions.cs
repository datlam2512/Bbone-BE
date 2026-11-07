namespace Bbone.Application;

public sealed class BusinessOptions
{
    public int HoldMinutes { get; set; } = 5;
    public int PaymentMinutes { get; set; } = 15;
    public int CancellationCutoffHours { get; set; } = 24;
    public long ShippingFee { get; set; } = 30000;
    public bool ScreeningEnabled { get; set; }
    public bool PrescriptionsEnabled { get; set; }
    public bool RequireMfaForPrivilegedUsers { get; set; } = true;
}
