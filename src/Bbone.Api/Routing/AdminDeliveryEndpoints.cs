using Bbone.Application;
using Bbone.Domain;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class AdminDeliveryEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin / Delivery").RequireAuthorization();

        admin.MapPost(
            "/shipments",
            (
                ShipmentInput request,
                HttpContext httpContext,
                DeliveryService service,
                CancellationToken cancellationToken
            ) => service.CreateAsync(request, IdempotencyKey(httpContext), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce)
            .WithMetadata(new RequiresIdempotencyKey());

        admin.MapGet(
            "/shipments",
            (
                string? search,
                string? carrier,
                ShipmentStatus? status,
                bool? overdue,
                DateTime? from,
                DateTime? to,
                int? page,
                int? size,
                DeliveryService service,
                CancellationToken cancellationToken
            ) => service.ListAsync(search, carrier, status, overdue, from, to, Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapGet(
            "/shipments/{id:guid}",
            (Guid id, DeliveryService service, CancellationToken cancellationToken) => service.DetailAsync(id, false, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapPost(
            "/shipments/{id:guid}/status",
            (
                Guid id,
                DeliveryChange request,
                HttpContext httpContext,
                DeliveryService service,
                CancellationToken cancellationToken
            ) => service.ChangeAsync(id, request, IdempotencyKey(httpContext), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce)
            .WithMetadata(new RequiresIdempotencyKey());

        admin.MapPost(
            "/shipment-events/{id:guid}/resolve",
            (
                Guid id,
                DeliveryResolution request,
                HttpContext httpContext,
                DeliveryService service,
                CancellationToken cancellationToken
            ) => service.ResolveEventAsync(id, request.Version, request.Apply, request.Reason, IdempotencyKey(httpContext), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin)
            .WithMetadata(new RequiresIdempotencyKey());

        admin.MapPost(
            "/shipments/{id:guid}/inspect-return",
            (
                Guid id,
                ReturnInspection request,
                HttpContext httpContext,
                DeliveryService service,
                CancellationToken cancellationToken
            ) => service.InspectReturnAsync(id, request.Version, request.Restock, request.Evidence, IdempotencyKey(httpContext), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce)
            .WithMetadata(new RequiresIdempotencyKey());
    }
}
