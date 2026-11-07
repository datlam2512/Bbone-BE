using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class ContentEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
            "/articles",
            (
                string? search,
                string? category,
                int? page,
                int? size,
                CareService service,
                CancellationToken cancellationToken
            ) => service.ArticlesAsync(search, category, Pagination(page, size), cancellationToken)
        )
            .WithTags("Content");

        api.MapGet(
            "/articles/{slug}",
            (string slug, CareService service, CancellationToken cancellationToken) => service.ArticleAsync(slug, cancellationToken)
        )
            .WithTags("Content");
    }
}
