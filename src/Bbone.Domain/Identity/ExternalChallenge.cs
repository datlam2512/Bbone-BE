namespace Bbone.Domain;

public sealed class ExternalChallenge : Entity
{
    public Guid? UserId { get; set; }
    public string Provider { get; set; } = "";
    public string NonceHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
