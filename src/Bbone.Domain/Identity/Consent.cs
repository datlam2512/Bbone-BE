namespace Bbone.Domain;

public sealed class Consent : Entity
{
    public Guid UserId { get; set; }
    public string Purpose { get; set; } = "";
    public string PolicyVersion { get; set; } = "";
    public bool Granted { get; set; }
}
