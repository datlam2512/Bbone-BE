namespace Bbone.Domain;

public sealed class AuditEvent : Entity
{
    public string BeforeJson { get; set; } = "{}";
    public string AfterJson { get; set; } = "{}";
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string Reason { get; set; } = "";
    public string CorrelationId { get; set; } = "";
}

