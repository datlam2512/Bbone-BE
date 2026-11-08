namespace Bbone.Domain;

public sealed class NotificationPreference : Entity
{
    public Guid UserId { get; set; }
    public bool Email { get; set; }
    public bool Push { get; set; }
    public bool Sms { get; set; }
    public bool Marketing { get; set; }
}
