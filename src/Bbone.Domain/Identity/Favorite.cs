namespace Bbone.Domain;

public sealed class Favorite : Entity
{
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public Guid TargetId { get; set; }
}
