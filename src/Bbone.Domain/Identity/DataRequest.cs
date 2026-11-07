namespace Bbone.Domain;

public sealed class DataRequest : Entity
{
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public string Note { get; set; } = "";
    public Guid? AssignedTo { get; set; }
}
