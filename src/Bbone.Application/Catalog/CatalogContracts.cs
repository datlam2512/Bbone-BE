namespace Bbone.Application;

public sealed record ClinicInput(string Name, string Address, string Phone, bool Active, Guid? Version, string? ImageUrl = null, Guid? ProfileVersion = null, double? Latitude = null, double? Longitude = null);
public sealed record ServiceInput(Guid ClinicId, string Name, long Price, int DurationMinutes, bool Active, Guid? Version);
public sealed record ProductInput(
    string Sku,
    string Name,
    string Category,
    string Brand,
    string Description,
    string ImageUrl,
    long Price,
    bool Published,
    bool Active,
    Guid? Version
);
