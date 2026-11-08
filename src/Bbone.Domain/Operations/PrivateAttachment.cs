namespace Bbone.Domain;

public sealed class PrivateAttachment : Entity
{
    public Guid OwnerId { get; set; }
    public string TargetKind { get; set; } = "";
    public Guid TargetId { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public string StorageKey { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public int Length { get; set; }
    public DateTime ScannedAt { get; set; }
}
