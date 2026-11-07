namespace Bbone.Domain;

public sealed class Encounter : Entity
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid ClinicId { get; set; }
    public Guid DoctorId { get; set; }
}
