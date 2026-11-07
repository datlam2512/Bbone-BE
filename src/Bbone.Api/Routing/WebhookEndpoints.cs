using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class WebhookEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var hooks = api.MapGroup("/webhooks").WithTags("Signed webhooks").AddEndpointFilter<WebhookFilter>().RequireRateLimiting("webhooks");

        hooks.MapPost(
            "/payments",
            (PaymentWebhook request, CommerceService service, CancellationToken cancellationToken) => service.PaymentResultAsync(request, cancellationToken)
        );

        hooks.MapPost(
            "/refunds",
            (RefundWebhook request, CommerceService service, CancellationToken cancellationToken) => service.RefundResultAsync(request, cancellationToken)
        );

        hooks.MapPost(
            "/carrier",
            (CarrierEvent request, DeliveryService service, CancellationToken cancellationToken) => service.CarrierAsync(request, cancellationToken)
        );
    }
}
