using Bbone.Application;

namespace Bbone.Api.Routing;

public static class DiscoveryEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var directory = api.MapGroup("/directory").WithTags("Directory");
        directory.MapGet("/products", (string? search, string? bodyArea, DirectoryService service, CancellationToken ct) =>
            service.ProductsAsync(search, bodyArea, ct));
        directory.MapGet("/products/{slug}", (string slug, DirectoryService service, CancellationToken ct) =>
            service.ProductAsync(slug, ct));
        directory.MapGet("/clinics", (string? search, string? area, DirectoryService service, CancellationToken ct) =>
            service.ClinicsAsync(search, area, ct));
        api.MapGet("/home/content", (DiscoveryService service, CancellationToken cancellationToken) =>
            service.HomeContentAsync(false, cancellationToken)).WithTags("Home");
        api.MapGet("/clinics/search", ([AsParameters] ClinicSearch request, DiscoveryService service, CancellationToken cancellationToken) =>
            service.ClinicsAsync(request, cancellationToken)).WithTags("Clinics");
        api.MapGet("/mobile/bootstrap", (string platform, string version, DiscoveryService service, CancellationToken cancellationToken) =>
            service.BootstrapAsync(platform, version, cancellationToken)).WithTags("Mobile");
        api.MapGet("/clinics/{id:guid}/profile", (Guid id, ClinicProfileService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken)).WithTags("Clinics");
        api.MapPut("/admin/clinics/{id:guid}/profile", (Guid id, ClinicProfileInput request, ClinicProfileService service, CancellationToken cancellationToken) =>
            service.SaveAsync(id, request, cancellationToken)).RequireAuthorization(ApiPolicies.ClinicManager).WithTags("Admin / Clinics");
        var admin = api.MapGroup("/admin/discovery").WithTags("Admin / Discovery").RequireAuthorization(ApiPolicies.Admin);
        admin.MapGet("/home", (DiscoveryService service, CancellationToken cancellationToken) => service.HomeContentAsync(true, cancellationToken));
        admin.MapPost("/home", (HomeSectionInput request, DiscoveryService service, CancellationToken cancellationToken) =>
            service.SaveHomeAsync(null, request, cancellationToken));
        admin.MapPut("/home/{id:guid}", (Guid id, HomeSectionInput request, DiscoveryService service, CancellationToken cancellationToken) =>
            service.SaveHomeAsync(id, request, cancellationToken));
        admin.MapPut("/mobile-policy", (MobilePolicyInput request, DiscoveryService service, CancellationToken cancellationToken) =>
            service.SaveMobileAsync(request, cancellationToken));
    }
}

