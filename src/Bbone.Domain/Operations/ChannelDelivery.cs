namespace Bbone.Domain;

public sealed class ChannelDelivery : Entity
{
    public Guid OutboxMessageId { get; set; }
    public string Channel { get; set; } = "";
    public string RecipientHash { get; set; } = "";
    public DateTime? SentAt { get; set; }
}
