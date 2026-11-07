namespace Bbone.Domain;

public sealed class UserRole : Entity
{
    public Guid UserId { get; set; }
    public string Role { get; set; } = "";
}
