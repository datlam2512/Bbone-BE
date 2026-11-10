namespace Bbone.Domain;

/// <summary>User-reported symptom guidance, separate from approved clinical screening.</summary>
public sealed class SymptomCheckRecord : Entity
{
    public Guid UserId { get; set; }
    public string Region { get; set; } = "";
    public string Revision { get; set; } = "";
    public string AnswersJson { get; set; } = "{}";
    public string Outcome { get; set; } = "";
    public string Advice { get; set; } = "";
}
