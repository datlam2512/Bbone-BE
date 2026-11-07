namespace Bbone.Domain;

public sealed class BookingHold : Entity
{
    public Guid UserId { get; set; }
    public Guid SlotId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool Released { get; set; }
    public bool Converted { get; set; }
}
