namespace Bbone.Domain;

public sealed class ScreeningDefinition : Entity
{
    public string Region { get; set; } = "";
    public string Label { get; set; } = "";
    public string QuestionsJson { get; set; } = "[]";
    public string RulesJson { get; set; } = "[]";
    public string Advice { get; set; } = "";
    public int Revision { get; set; } = 1;
    public Guid AuthorId { get; set; }
    public Guid? ApprovedBy { get; set; }
    public bool Published { get; set; }
}
