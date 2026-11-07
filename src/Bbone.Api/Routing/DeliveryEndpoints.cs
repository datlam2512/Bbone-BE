using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class DeliveryEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
            "/shipments/{id:guid}",
            (Guid id, DeliveryService service, CancellationToken cancellationToken) => service.DetailAsync(id, true, cancellationToken)
        )
            .RequireAuthorization();
    }
}
