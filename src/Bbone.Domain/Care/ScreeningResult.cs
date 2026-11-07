namespace Bbone.Domain;

public sealed class ScreeningResult : Entity
{
    public Guid UserId { get; set; }
    public Guid DefinitionId { get; set; }
    public int Revision { get; set; }
    public string Region { get; set; } = "";
    public string AnswersJson { get; set; } = "{}";
    public string Level { get; set; } = "";
    public string AdviceSnapshot { get; set; } = "";
    public bool SharedWithDoctor { get; set; }
}
