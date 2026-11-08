using Bbone.Application;
using Bbone.Domain;
using Bbone.Api.Routing;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api;

public sealed record DeliverySimulationRequest(Guid Version, ShipmentStatus Status, string Reason, DateTime OccurredAt);

public static class DeliverySimulationEndpoints
{
    public static void MapDeliverySimulation(this WebApplication app)
    {
        app.MapPost("/api/v1/simulation/shipments/{id:guid}/advance", (Guid id, DeliverySimulationRequest request,
            HttpContext context, DeliveryService service, CancellationToken cancellationToken) =>
            service.ChangeAsync(id, new DeliveryChange(request.Version, request.Status,
                request.Reason, "SIMULATION-" + id, request.OccurredAt, null), IdempotencyKey(context), cancellationToken))
            .RequireAuthorization(ApiPolicies.Commerce).WithMetadata(new RequiresIdempotencyKey())
            .WithTags("Development only simulation").WithSummary("Mô phỏng mốc giao hàng, không gọi hãng vận chuyển");
    }
}
