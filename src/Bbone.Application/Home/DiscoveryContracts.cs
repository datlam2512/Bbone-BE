namespace Bbone.Application;

public sealed record HomeSectionInput(string Kind, string Title, string Content, string Link, int Position,
    DateTime? StartsAt, DateTime? EndsAt, bool Published, Guid? Version);
public sealed record MobilePolicyInput(string Platform, string MinimumVersion, string LatestVersion,
    string StoreUrl, string Message, Guid? Version);
public sealed record ClinicSearch(string? Search, string? Area, Guid? ServiceId, double? Latitude,
    double? Longitude, double? RadiusKm, double? MinimumRating, string? Sort, int? Page, int? Size);
