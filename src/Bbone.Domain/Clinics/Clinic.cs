namespace Bbone.Domain;

public sealed class Clinic : Entity
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool Active { get; set; } = true;
}
