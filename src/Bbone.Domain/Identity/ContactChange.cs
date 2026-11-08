namespace Bbone.Domain;

public sealed class ContactChange : Entity
{
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public string Value { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
