using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class AdminIdentityEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin / Accounts").RequireAuthorization();

        admin.MapGet(
            "/users",
            (string? search, int? page, int? size, AdminService service, CancellationToken cancellationToken) => service.UsersAsync(search, Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapGet("/users/{id:guid}/access", (Guid id, AdminService service, CancellationToken cancellationToken) =>
            service.UserAccessAsync(id, cancellationToken)).RequireAuthorization(ApiPolicies.Admin);

        admin.MapPut(
            "/users/{id:guid}",
            (Guid id, UserAdminInput request, AdminService service, CancellationToken cancellationToken) => service.UpdateUserAsync(id, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapGet(
            "/data-requests",
            (int? page, int? size, AdminReadQueries queries, CancellationToken cancellationToken) => queries.DataRequestsAsync(Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapPost(
            "/data-requests/{id:guid}/status",
            (Guid id, DataDecision request, AdminService service, CancellationToken cancellationToken) => service.HandleRequestAsync(id, request.Version, request.Status, request.Note, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);
    }
}
