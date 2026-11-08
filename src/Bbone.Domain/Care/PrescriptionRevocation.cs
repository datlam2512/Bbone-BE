namespace Bbone.Domain;

public sealed class PrescriptionRevocation : Entity
{
    public Guid PrescriptionId { get; set; }
    public Guid DoctorId { get; set; }
    public string Reason { get; set; } = "";
}
