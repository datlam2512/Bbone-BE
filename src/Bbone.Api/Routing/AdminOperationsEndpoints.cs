using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class AdminOperationsEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin / Operations").RequireAuthorization();

        admin.MapGet(
            "/audit",
            (
                string? type,
                Guid? entityId,
                int? page,
                int? size,
                AdminService service,
                CancellationToken cancellationToken
            ) => service.AuditAsync(type, entityId, Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapGet(
            "/outbox",
            (int? page, int? size, AdminService service, CancellationToken cancellationToken) => service.OutboxAsync(Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapPost(
            "/outbox/{id:guid}/retry",
            async (Guid id, VersionRequest request, AdminService service, CancellationToken cancellationToken) =>
            {
                await service.RetryJobAsync(id, request.Version, cancellationToken);
                return Results.NoContent();
            }
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapGet(
            "/dashboard",
            (Guid? clinicId, DateTime from, DateTime to, AdminService service, CancellationToken cancellationToken) => service.DashboardAsync(clinicId, from, to, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Reporting);
    }
}
