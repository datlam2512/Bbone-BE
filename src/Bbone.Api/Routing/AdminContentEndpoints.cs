using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class AdminContentEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin / Content").RequireAuthorization();

        admin.MapPost(
            "/articles",
            (ArticleInput request, CareService service, CancellationToken cancellationToken) => service.SaveArticleAsync(null, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Content);

        admin.MapPut(
            "/articles/{id:guid}",
            (Guid id, ArticleInput request, CareService service, CancellationToken cancellationToken) => service.SaveArticleAsync(id, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Content);

        admin.MapPost(
            "/articles/{id:guid}/publish",
            (Guid id, PublishRequest request, CareService service, CancellationToken cancellationToken) => service.PublishArticleAsync(id, request.Version, request.Published, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ContentReviewer);

        admin.MapPost(
            "/screening/definitions",
            (ScreeningInput request, CareService service, CancellationToken cancellationToken) => service.CreateDefinitionAsync(request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Doctor);

        admin.MapPost(
            "/screening/definitions/{id:guid}/publish",
            (Guid id, VersionRequest request, CareService service, CancellationToken cancellationToken) => service.PublishDefinitionAsync(id, request.Version, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Doctor);

        admin.MapPost(
            "/reviews/{id:guid}/moderate",
            (Guid id, PublishRequest request, AdminService service, CancellationToken cancellationToken) => service.ModerateAsync(id, request.Version, request.Published, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ContentReviewer);

        admin.MapGet(
            "/articles",
            (int? page, int? size, AdminReadQueries queries, CancellationToken cancellationToken) => queries.ArticlesAsync(Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ContentStaff);

        admin.MapGet(
            "/screening/definitions",
            (int? page, int? size, AdminReadQueries queries, CancellationToken cancellationToken) => queries.ScreeningDefinitionsAsync(Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Doctor);

        admin.MapGet(
            "/reviews",
            (int? page, int? size, AdminReadQueries queries, CancellationToken cancellationToken) => queries.ReviewsAsync(Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ContentReviewer);
    }
}
