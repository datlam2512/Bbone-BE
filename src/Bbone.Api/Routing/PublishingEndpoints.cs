using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class PublishingEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/admin/article-revisions", (string? status, int? page, int? size, PublishingService service, CancellationToken cancellationToken) =>
            service.ListAsync(status, Pagination(page, size), cancellationToken)).RequireAuthorization(ApiPolicies.ContentStaff).WithTags("Admin / Content");
        api.MapGet("/admin/article-revisions/{id:guid}", (Guid id, PublishingService service, CancellationToken cancellationToken) =>
            service.DetailAsync(id, cancellationToken)).RequireAuthorization(ApiPolicies.ContentStaff).WithTags("Admin / Content");
        api.MapPost("/admin/article-revisions/{id:guid}/reject", (Guid id, RejectRevisionRequest request, PublishingService service, CancellationToken cancellationToken) =>
            service.RejectAsync(id, request, cancellationToken)).RequireAuthorization(ApiPolicies.ContentReviewer).WithTags("Admin / Content");

        api.MapGet("/articles/{slug}/references", (string slug, PublishingService service, CancellationToken cancellationToken) =>
            service.ReferencesAsync(slug, cancellationToken)).WithTags("Content");
        api.MapPost("/admin/articles/{id:guid}/revisions", (Guid id, RevisionInput request, PublishingService service, CancellationToken cancellationToken) =>
            service.CreateAsync(id, request, cancellationToken)).RequireAuthorization(ApiPolicies.Content).WithTags("Admin / Content");
        api.MapPost("/admin/article-revisions/{id:guid}/approve", (Guid id, ApproveRevisionRequest request, PublishingService service, CancellationToken cancellationToken) =>
            service.ApproveAsync(id, request, cancellationToken)).RequireAuthorization(ApiPolicies.ContentReviewer).WithTags("Admin / Content");
        api.MapGet("/screening/results/{id:guid}/recommendations", (Guid id, ScreeningRecommendationsService service, CancellationToken cancellationToken) =>
            service.GetAsync(id, cancellationToken)).RequireAuthorization().WithTags("Screening");
        api.MapPost("/screening/anonymous", (AnonymousScreeningInput request, AnonymousScreeningService service, CancellationToken cancellationToken) =>
            service.AssessAsync(request, cancellationToken)).WithTags("Screening");
        api.MapPost("/screening/claim", (ScreeningClaimRequest request, HttpContext httpContext, AnonymousScreeningService service, CancellationToken cancellationToken) =>
            service.ClaimAsync(request, IdempotencyKey(httpContext), cancellationToken))
            .RequireAuthorization().WithMetadata(new RequiresIdempotencyKey()).WithTags("Screening");
    }
}

