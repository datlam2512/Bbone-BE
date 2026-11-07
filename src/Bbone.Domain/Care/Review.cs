namespace Bbone.Domain;

public sealed class Review : Entity
{
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public Guid TargetId { get; set; }
    public Guid EligibilityId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public bool Published { get; set; }
}
