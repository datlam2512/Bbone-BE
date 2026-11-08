namespace Bbone.Domain;

public sealed class SelfReportedHealth : Entity
{
    public Guid UserId { get; set; }
    public string Allergies { get; set; } = "";
    public string Conditions { get; set; } = "";
    public string Medications { get; set; } = "";
    public string Note { get; set; } = "";
}
