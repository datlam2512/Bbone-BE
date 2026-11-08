namespace Bbone.Domain;

public sealed class MobilePolicy : Entity
{
    public string Platform { get; set; } = "";
    public string MinimumVersion { get; set; } = "1.0.0";
    public string LatestVersion { get; set; } = "1.0.0";
    public string StoreUrl { get; set; } = "";
    public string Message { get; set; } = "";
}
