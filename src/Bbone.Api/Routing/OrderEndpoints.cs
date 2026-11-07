using Bbone.Application;
using Bbone.Domain;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class OrderEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var orders = api.MapGroup("/orders").WithTags("Orders").RequireAuthorization();

        orders.MapPost(
            "/",
            (
                CheckoutRequest request,
                HttpContext httpContext,
                CommerceService service,
                CancellationToken cancellationToken
            ) => service.CheckoutAsync(request, IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());

        orders.MapGet(
            "/",
            (OrderStatus? status, int? page, int? size, CommerceService service, CancellationToken cancellationToken) => service.ListAsync(false, status, Pagination(page, size), cancellationToken)
        );

        orders.MapGet("/{id:guid}", (Guid id, CommerceService service, CancellationToken cancellationToken) => service.DetailAsync(id, cancellationToken));

        orders.MapPost(
            "/{id:guid}/cancel",
            (
                Guid id,
                ReasonRequest request,
                HttpContext httpContext,
                CommerceService service,
                CancellationToken cancellationToken
            ) => service.CancelAsync(id, request.Version, request.Reason, IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());

        orders.MapPost(
            "/{id:guid}/payments",
            (Guid id, HttpContext httpContext, CommerceService service, CancellationToken cancellationToken) => service.CreatePaymentAsync(id, IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());
    }
}
