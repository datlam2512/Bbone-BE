namespace Bbone.Domain;

public sealed class Session : Entity
{
    public string RoleContext { get; set; } = "";
    public Guid UserId { get; set; }
    public string RefreshHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
