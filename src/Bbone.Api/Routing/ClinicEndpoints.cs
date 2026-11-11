using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class ClinicEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/services/{id:guid}/availability", (Guid id, DateTime from, DateTime to, BookingService service, CancellationToken cancellationToken) =>
            service.AvailabilityAsync(id, from, to, cancellationToken)).WithTags("Clinics");

        api.MapGet(
            "/clinics",
            (string? search, int? page, int? size, CatalogService service, CancellationToken cancellationToken) => service.ClinicsAsync(search, Pagination(page, size), cancellationToken)
        )
            .WithTags("Clinics");

        api.MapGet(
            "/clinics/{id:guid}",
            (Guid id, CatalogService service, CancellationToken cancellationToken) => service.ClinicAsync(id, cancellationToken)
        )
            .WithTags("Clinics");

        api.MapGet(
            "/services/{id:guid}/slots",
            (
                Guid id,
                DateTime from,
                DateTime to,
                int? page,
                int? size,
                bool? includeFull,
                BookingService service,
                CancellationToken cancellationToken
            ) => service.SlotsAsync(id, from, to, Pagination(page, size), cancellationToken, includeFull == true)
        )
            .WithTags("Bookings");
    }
}
