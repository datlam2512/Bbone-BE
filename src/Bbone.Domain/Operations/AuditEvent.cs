namespace Bbone.Domain;

public sealed class AuditEvent : Entity
{
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string Reason { get; set; } = "";
    public string CorrelationId { get; set; } = "";
}
