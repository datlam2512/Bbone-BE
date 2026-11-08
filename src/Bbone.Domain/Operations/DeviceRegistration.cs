namespace Bbone.Domain;

public sealed class DeviceRegistration : Entity
{
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public string Platform { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public string ProtectedToken { get; set; } = "";
    public bool Active { get; set; } = true;
}
