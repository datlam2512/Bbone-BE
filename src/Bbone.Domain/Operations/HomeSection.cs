namespace Bbone.Domain;

public sealed class HomeSection : Entity
{
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string Link { get; set; } = "";
    public int Position { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public bool Published { get; set; }
}
