namespace Bbone.Domain;

public sealed class ClinicGrant : Entity
{
    public Guid UserId { get; set; }
    public Guid ClinicId { get; set; }
}
