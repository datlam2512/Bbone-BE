namespace Bbone.Domain;

public sealed class Slot : Entity
{
    public Guid ClinicId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public int Capacity { get; set; } = 1;
    public int Reserved { get; set; }
    public bool Active { get; set; } = true;
}
