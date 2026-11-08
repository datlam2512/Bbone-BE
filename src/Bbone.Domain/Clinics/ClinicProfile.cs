namespace Bbone.Domain;

public sealed class ClinicProfile : Entity
{
    public Guid ClinicId { get; set; }
    public string Introduction { get; set; } = "";
    public string ImagesJson { get; set; } = "[]";
    public string AmenitiesJson { get; set; } = "[]";
    public string BookingPolicy { get; set; } = "";
    public string WorkingHours { get; set; } = "";
}
