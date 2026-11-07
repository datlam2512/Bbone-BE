namespace Bbone.Domain;

public sealed class Notification : Entity
{
    public Guid UserId { get; set; }
    public string EventKey { get; set; } = "";
    public string Title { get; set; } = "";
    public string Link { get; set; } = "";
    public DateTime? ReadAt { get; set; }
}
