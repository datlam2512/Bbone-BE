namespace Bbone.Domain;

public sealed class ExternalIdentity : Entity
{
    public Guid UserId { get; set; }
    public string Provider { get; set; } = "";
    public string Subject { get; set; } = "";
}
