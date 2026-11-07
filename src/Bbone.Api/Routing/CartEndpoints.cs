using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class CartEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var cart = api.MapGroup("/cart").WithTags("Cart").RequireAuthorization();

        cart.MapPost(
            "/merge",
            (
                CartMergeItem[] request,
                HttpContext httpContext,
                CommerceService service,
                CancellationToken cancellationToken
            ) => service.MergeCartAsync(request, IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());

        cart.MapGet("/", (CommerceService service, CancellationToken cancellationToken) => service.CartAsync(cancellationToken));

        cart.MapPut(
            "/items",
            (CartRequest request, CommerceService service, CancellationToken cancellationToken) => service.SetCartAsync(request.ProductId, request.Quantity, request.Version, cancellationToken)
        );

        cart.MapDelete(
            "/items/{id:guid}",
            async (Guid id, Guid version, CommerceService service, CancellationToken cancellationToken) =>
            {
                await service.RemoveCartAsync(id, version, cancellationToken);
                return Results.NoContent();
            }
        );

        cart.MapGet("/quote", (string? coupon, CommerceService service, CancellationToken cancellationToken) => service.QuoteAsync(coupon, cancellationToken));
    }
}
