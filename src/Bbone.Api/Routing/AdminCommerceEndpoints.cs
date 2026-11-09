using Bbone.Application;
using Bbone.Domain;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class AdminCommerceEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin / Orders and payments").RequireAuthorization();

        admin.MapGet(
            "/orders",
            (OrderStatus? status, int? page, int? size, CommerceService service, CancellationToken cancellationToken) => service.ListAsync(true, status, Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.CommerceOrFinance);

        admin.MapPost("/orders/{id:guid}/cancellation-decision",
            (Guid id, CancellationDecision request, HttpContext httpContext, CommerceService service, CancellationToken cancellationToken) =>
                service.DecideCancellationAsync(id, request, IdempotencyKey(httpContext), cancellationToken))
            .RequireAuthorization(ApiPolicies.Commerce)
            .WithMetadata(new RequiresIdempotencyKey());

        admin.MapPost(
            "/orders/{id:guid}/complete",
            (Guid id, VersionRequest request, CommerceService service, CancellationToken cancellationToken) => service.CompleteAsync(id, request.Version, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapPost(
            "/orders/{id:guid}/process",
            (Guid id, VersionRequest request, CommerceService service, CancellationToken cancellationToken) => service.ProcessAsync(id, request.Version, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapPost(
            "/orders/{id:guid}/cod",
            (Guid id, CodRequest request, CommerceService service, CancellationToken cancellationToken) => service.CollectCodAsync(id, request.Version, request.Evidence, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Finance);

        admin.MapPost(
            "/refunds/{id:guid}/decision",
            (Guid id, RefundDecision request, CommerceService service, CancellationToken cancellationToken) => service.ApproveRefundAsync(id, request.Version, request.Approve, request.Reason, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Finance);

        admin.MapGet(
            "/refunds",
            (int? page, int? size, AdminReadQueries queries, CancellationToken cancellationToken) => queries.RefundsAsync(Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Finance);
    }
}
