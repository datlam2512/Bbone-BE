namespace Bbone.Domain;

public sealed class OutboxMessage : Entity
{
    public string Kind { get; set; } = "";
    public string Payload { get; set; } = "{}";
    public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string LastError { get; set; } = "";
}
