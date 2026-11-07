using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class PaymentEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapPost(
            "/refunds",
            (
                RefundRequest request,
                HttpContext httpContext,
                CommerceService service,
                CancellationToken cancellationToken
            ) => service.RequestRefundAsync(request.PaymentId, request.Amount, request.Reason, IdempotencyKey(httpContext), cancellationToken)
        )
            .RequireAuthorization()
            .WithMetadata(new RequiresIdempotencyKey());
    }
}
