using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class CatalogEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
            "/products",
            (
                string? search,
                string? category,
                string? bodyArea,
                bool? groupSizes,
                string? brand,
                long? min,
                long? max,
                string? sort,
                int? page,
                int? size,
                CatalogService service,
                CancellationToken cancellationToken
            ) => service.ProductsAsync(search, category, brand, min, max, sort, Pagination(page, size), cancellationToken, bodyArea, groupSizes == true)
        )
            .WithTags("Products");

        api.MapGet(
            "/products/{id:guid}",
            (Guid id, CatalogService service, CancellationToken cancellationToken) => service.ProductAsync(id, cancellationToken)
        )
            .WithTags("Products");

        api.MapGet(
            "/reviews",
            (string kind, Guid target, int? page, int? size, AdminService service, CancellationToken cancellationToken) => service.ReviewsAsync(kind, target, Pagination(page, size), cancellationToken)
        );

        api.MapPost(
            "/reviews",
            (ReviewRequest request, AccountService service, CancellationToken cancellationToken) => service.ReviewAsync(request.Kind, request.TargetId, request.EligibilityId, request.Rating, request.Comment, cancellationToken)
        )
            .RequireAuthorization();
    }
}
