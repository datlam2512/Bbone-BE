namespace Bbone.Domain;

/// <summary>A dated closure blocks both generated and manually created appointments.</summary>
public sealed class ClinicClosure : Entity
{
    public Guid ClinicId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Reason { get; set; } = "";
}
