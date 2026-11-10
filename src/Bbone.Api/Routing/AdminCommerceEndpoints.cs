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
            (OrderStatus? status, bool? cancellationPending, int? page, int? size, CommerceService service, CancellationToken cancellationToken) => service.ListAsync(true, status, Pagination(page, size), cancellationToken, cancellationPending)
        )
            .RequireAuthorization(ApiPolicies.CommerceOrFinance);

        admin.MapGet("/refunds/{id:guid}", (Guid id, RefundDestinationService service, CancellationToken cancellationToken) => service.DetailAsync(id, cancellationToken)).RequireAuthorization(ApiPolicies.Finance);
        api.MapGet("/payments/config", (IExternalPayments provider) => new { provider.Available, provider = provider.Name,
            isSimulation = provider.Name == "VietQrSimulation", beneficiary = provider is IBankTransferDetails bank ? bank.Beneficiary : null }).WithTags("Payments");
        admin.MapPost("/orders/{id:guid}/confirm", (Guid id, VersionRequest request, CommerceService service, CancellationToken cancellationToken) => service.ConfirmAsync(id, request.Version, cancellationToken)).RequireAuthorization(ApiPolicies.Commerce);
        admin.MapPost("/payments/{id:guid}/bank-receipt", (Guid id, ConfirmBankPayment request, HttpContext context, CommerceService service, CancellationToken cancellationToken) => service.ConfirmBankPaymentAsync(id, request, IdempotencyKey(context), cancellationToken)).RequireAuthorization(ApiPolicies.Finance).WithMetadata(new RequiresIdempotencyKey());
        api.MapGet("/refunds/{id:guid}/destination", (Guid id, RefundDestinationService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken)).RequireAuthorization();
        api.MapPut("/refunds/{id:guid}/destination", (Guid id, RefundDestinationInput request, RefundDestinationService service, CancellationToken cancellationToken) => service.SaveAsync(id, request, cancellationToken)).RequireAuthorization();
        admin.MapPost("/refunds/{id:guid}/manual-start", (Guid id, VersionRequest request, RefundDestinationService service, CancellationToken cancellationToken) => service.StartAsync(id, request.Version, cancellationToken)).RequireAuthorization(ApiPolicies.Finance);
        admin.MapPost("/refunds/{id:guid}/bank-evidence", (Guid id, ManualRefundInput request, HttpContext context, ManualRefundService service, CancellationToken cancellationToken) => service.CompleteAsync(id, request, IdempotencyKey(context), cancellationToken)).RequireAuthorization(ApiPolicies.Finance).WithMetadata(new RequiresIdempotencyKey());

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
