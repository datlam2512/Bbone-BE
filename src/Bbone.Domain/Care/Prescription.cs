namespace Bbone.Domain;

public sealed class Prescription : Entity
{
    public Guid ClinicalRecordId { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public string ItemsJson { get; set; } = "[]";
    public string Note { get; set; } = "";
    public DateTime? SignedAt { get; set; }
    public string CanonicalPayload { get; set; } = "";
    public string ContentHash { get; set; } = "";
    public string Signature { get; set; } = "";
    public string Certificate { get; set; } = "";
    public bool PublishedToPatient { get; set; }
}
