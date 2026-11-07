namespace Bbone.Domain;

public sealed class AppointmentEvent : Entity
{
    public Guid AppointmentId { get; set; }
    public Guid ActorId { get; set; }
    public string Action { get; set; } = "";
    public string Reason { get; set; } = "";
}
