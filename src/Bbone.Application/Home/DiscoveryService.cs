using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class DiscoveryService(IBboneDb database, ApplicationOperations operations, TimeProvider clock)
{
    public Task<List<HomeSection>> HomeContentAsync(bool admin, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var query = database.HomeSections.AsNoTracking();
        if (!admin) query = query.Where(x => x.Published && (x.StartsAt == null || x.StartsAt <= now) && (x.EndsAt == null || x.EndsAt > now));
        return query.OrderBy(x => x.Position).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    public async Task<HomeSection> SaveHomeAsync(Guid? id, HomeSectionInput request, CancellationToken cancellationToken)
    {
        Guard.Against(request.Kind is not ("Banner" or "FAQ" or "Introduction"), "INVALID_KIND", "Loại nội dung không hợp lệ.");
        Guard.Against(request.StartsAt.HasValue && request.EndsAt <= request.StartsAt, "INVALID_RANGE", "Thời hạn không hợp lệ.");
        if (request.StartsAt.HasValue) RequestDates.RequireUtc(request.StartsAt.Value);
        if (request.EndsAt.HasValue) RequestDates.RequireUtc(request.EndsAt.Value);
        Guard.Against(request.Link.Length > 0 && (!request.Link.StartsWith('/') || request.Link.StartsWith("//") || request.Link.Contains('\\')),
            "INVALID_LINK", "Liên kết phải là đường dẫn nội bộ.");
        var section = id.HasValue ? Guard.Found(await database.HomeSections.FindAsync([id.Value], cancellationToken)) : new HomeSection();
        if (id.HasValue) Guard.Version(section, request.Version ?? Guid.Empty);
        section.Kind = request.Kind;
        section.Title = Guard.Text(request.Title, "Tiêu đề", 300);
        section.Content = Guard.Text(request.Content, "Nội dung", 2000, false);
        section.Link = request.Link;
        section.Position = request.Position;
        section.StartsAt = request.StartsAt;
        section.EndsAt = request.EndsAt;
        section.Published = request.Published;
        if (!id.HasValue) database.HomeSections.Add(section);
        operations.RecordAudit("HomeContentSaved", section);
        await database.SaveChangesAsync(cancellationToken);
        return section;
    }

    public async Task<MobilePolicy> SaveMobileAsync(MobilePolicyInput request, CancellationToken cancellationToken)
    {
        Guard.Against(request.Platform is not ("ios" or "android"), "INVALID_PLATFORM", "Nền tảng không hợp lệ.");
        Guard.Against(!Version.TryParse(request.MinimumVersion, out var minimum) || !Version.TryParse(request.LatestVersion, out var latest) || minimum > latest,
            "INVALID_VERSION", "Phiên bản phải là số và minimum không vượt latest.");
        Guard.Against(!Uri.TryCreate(request.StoreUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https", "INVALID_URL", "Store URL cần HTTPS.");
        var policy = await database.MobilePolicies.SingleOrDefaultAsync(x => x.Platform == request.Platform, cancellationToken);
        if (policy == null) { policy = new MobilePolicy { Platform = request.Platform }; database.MobilePolicies.Add(policy); }
        else Guard.Version(policy, request.Version ?? Guid.Empty);
        policy.MinimumVersion = request.MinimumVersion;
        policy.LatestVersion = request.LatestVersion;
        policy.StoreUrl = request.StoreUrl;
        policy.Message = Guard.Text(request.Message, "Thông báo", 1000, false);
        operations.RecordAudit("MobilePolicySaved", policy);
        await database.SaveChangesAsync(cancellationToken);
        return policy;
    }

    public async Task<object> BootstrapAsync(string platform, string version, CancellationToken cancellationToken)
    {
        Guard.Against(platform is not ("ios" or "android") || !Version.TryParse(version, out _), "INVALID_PLATFORM_VERSION", "Nền tảng/phiên bản không hợp lệ.");
        var policy = await database.MobilePolicies.AsNoTracking().SingleOrDefaultAsync(x => x.Platform == platform, cancellationToken);
        return new
        {
            serverTime = clock.GetUtcNow(), apiVersion = "v1", policy,
            updateRequired = policy != null && Version.Parse(version) < Version.Parse(policy.MinimumVersion),
            updateAvailable = policy != null && Version.Parse(version) < Version.Parse(policy.LatestVersion),
            content = await HomeContentAsync(false, cancellationToken)
        };
    }

    public async Task<object> ClinicsAsync(ClinicSearch request, CancellationToken cancellationToken)
    {
        Guard.Against(request.Latitude.HasValue != request.Longitude.HasValue ||
            request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180 ||
            request.RadiusKm is <= 0 or > 500 || request.MinimumRating is < 0 or > 5,
            "INVALID_FILTER", "Bộ lọc vị trí/đánh giá không hợp lệ.");
        Guard.Against((request.RadiusKm.HasValue || request.Sort == "distance") && !request.Latitude.HasValue,
            "LOCATION_REQUIRED", "Cần tọa độ để lọc hoặc sắp xếp khoảng cách.");
        var query = database.Clinics.AsNoTracking().Where(x => x.Active);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Name.ToLower().Contains(term) || x.Address.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(request.Area))
        {
            var area = request.Area.Trim().ToLowerInvariant();
            query = area == "tp.hcm"
                ? query.Where(x => x.Address.ToLower().Contains("tp.hcm") ||
                    x.Address.ToLower().Contains("tp. hcm") || x.Address.ToLower().Contains("hồ chí minh"))
                : query.Where(x => x.Address.ToLower().Contains(area));
        }
        if (request.ServiceId.HasValue)
        {
            var serviceName = await database.ClinicServices.Where(x => x.Id == request.ServiceId && x.Active).Select(x => x.Name).SingleOrDefaultAsync(cancellationToken);
            Guard.Found(serviceName);
            query = query.Where(x => database.ClinicServices.Any(s => s.ClinicId == x.Id && s.Active && s.Name == serviceName));
        }
        // Bounding box limits candidate reads. Haversine is applied to that same candidate set for list and markers.
        if (request.RadiusKm.HasValue)
        {
            var lat = request.Latitude!.Value;
            var lon = request.Longitude!.Value;
            var latitudeDelta = request.RadiusKm.Value / 111.0;
            var longitudeDelta = request.RadiusKm.Value / (111.0 * Math.Max(0.01, Math.Cos(lat * Math.PI / 180)));
            query = query.Where(x => x.Latitude.HasValue && x.Longitude.HasValue &&
                x.Latitude >= lat - latitudeDelta && x.Latitude <= lat + latitudeDelta);
            if (lon - longitudeDelta >= -180 && lon + longitudeDelta <= 180)
                query = query.Where(x => x.Longitude >= lon - longitudeDelta && x.Longitude <= lon + longitudeDelta);
        }
        var candidates = await query.OrderBy(x => x.Id).Take(5001).ToListAsync(cancellationToken);
        Guard.Against(candidates.Count > 5000, "SEARCH_TOO_BROAD", "Thu hẹp khu vực tìm kiếm.");
        var ids = candidates.Select(x => x.Id).ToArray();
        var ratings = await database.Reviews.AsNoTracking().Where(x => x.Kind == "Clinic" && x.Published && ids.Contains(x.TargetId))
            .GroupBy(x => x.TargetId).Select(x => new { Id = x.Key, Rating = x.Average(r => (double)r.Rating), Count = x.Count() })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var results = candidates.Select(clinic => new
        {
            clinic,
            distanceKm = request.Latitude.HasValue && clinic.Latitude.HasValue && clinic.Longitude.HasValue
                ? (double?)DistanceKm(request.Latitude.Value, request.Longitude!.Value, clinic.Latitude.Value, clinic.Longitude.Value) : null,
            rating = ratings.TryGetValue(clinic.Id, out var rating) ? (double?)rating.Rating : null,
            reviewCount = ratings.TryGetValue(clinic.Id, out var count) ? count.Count : 0
        }).Where(x => (!request.RadiusKm.HasValue || x.distanceKm <= request.RadiusKm) &&
            (!request.MinimumRating.HasValue || x.rating >= request.MinimumRating));
        results = request.Sort switch
        {
            "distance" => results.OrderBy(x => x.distanceKm).ThenBy(x => x.clinic.Id),
            "rating" => results.OrderByDescending(x => x.rating).ThenBy(x => x.clinic.Id),
            _ => results.OrderBy(x => x.clinic.Name).ThenBy(x => x.clinic.Id)
        };
        var all = results.ToList();
        var page = new PageRequest(request.Page ?? 1, request.Size ?? 20);
        var pageItems = all.Skip(page.Offset).Take(page.Limit).ToArray();
        var pageClinicIds = pageItems.Select(x => x.clinic.Id).ToArray();
        var profiles = await database.ClinicProfiles.AsNoTracking().Where(x => pageClinicIds.Contains(x.ClinicId))
            .Select(x => new { x.ClinicId, x.ImagesJson }).ToDictionaryAsync(x => x.ClinicId, x => x.ImagesJson, cancellationToken);
        var items = pageItems.Select(x => new { x.clinic, x.distanceKm, x.rating, x.reviewCount,
            images = profiles.TryGetValue(x.clinic.Id, out var json) ? ReadImages(json) : Array.Empty<string>() });
        return new { total = all.Count, items,
            distanceMethod = "Khoảng cách đường chim bay (Haversine), không phải quãng đường lái xe" };
    }

    private static string[] ReadImages(string json)
    {
        try { return System.Text.Json.JsonSerializer.Deserialize<string[]>(json) ?? []; }
        catch (System.Text.Json.JsonException) { return []; }
    }

    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double radians = Math.PI / 180;
        var a = Math.Pow(Math.Sin((lat2 - lat1) * radians / 2), 2) +
            Math.Cos(lat1 * radians) * Math.Cos(lat2 * radians) * Math.Pow(Math.Sin((lon2 - lon1) * radians / 2), 2);
        return 6371 * 2 * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }
}

