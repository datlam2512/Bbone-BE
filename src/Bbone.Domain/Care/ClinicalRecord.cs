namespace Bbone.Domain;

public sealed class ClinicalRecord : Entity
{
    public Guid EncounterId { get; set; }
    public Guid AuthorId { get; set; }
    public string Notes { get; set; } = "";
    public string Diagnosis { get; set; } = "";
    public string PrescriptionJson { get; set; } = "[]";
    public DateTime? SignedAt { get; set; }
    public bool PublishedToPatient { get; set; }
    public Guid? AmendmentOf { get; set; }
    public string AmendmentReason { get; set; } = "";
}
