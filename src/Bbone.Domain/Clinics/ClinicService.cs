namespace Bbone.Domain;

public sealed class ClinicService : Entity
{
    public Guid ClinicId { get; set; }
    public string Name { get; set; } = "";
    public long Price { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public bool Active { get; set; } = true;
}
