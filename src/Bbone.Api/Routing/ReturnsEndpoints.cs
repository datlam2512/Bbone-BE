using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class ReturnsEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var mine = api.MapGroup("/returns").RequireAuthorization().WithTags("Returns");
        mine.MapGet("/", (int? page, int? size, ReturnsService service, CancellationToken cancellationToken) =>
            service.ListAsync(false, Pagination(page, size), cancellationToken));
        mine.MapGet("/{id:guid}", (Guid id, ReturnsService service, CancellationToken cancellationToken) => service.DetailAsync(id, cancellationToken));
        mine.MapPost("/", (ReturnInput request, HttpContext httpContext, ReturnsService service, CancellationToken cancellationToken) =>
            service.CreateAsync(request, IdempotencyKey(httpContext), cancellationToken)).WithMetadata(new RequiresIdempotencyKey());
        var admin = api.MapGroup("/admin/returns").RequireAuthorization(ApiPolicies.Commerce).WithTags("Admin / Returns");
        admin.MapGet("/", (int? page, int? size, ReturnsService service, CancellationToken cancellationToken) =>
            service.ListAsync(true, Pagination(page, size), cancellationToken));
        admin.MapPost("/{id:guid}/decision", (Guid id, ReturnDecision request, ReturnsService service, CancellationToken cancellationToken) =>
            service.DecideAsync(id, request, cancellationToken));
        admin.MapPost("/{id:guid}/receive", (Guid id, ReturnReceipt request, HttpContext httpContext, ReturnsService service, CancellationToken cancellationToken) =>
            service.ReceiveAsync(id, request, IdempotencyKey(httpContext), cancellationToken)).WithMetadata(new RequiresIdempotencyKey());
        api.MapPost("/admin/refunds/{id:guid}/cod-evidence", (Guid id, ManualRefundInput request, HttpContext context, ManualRefundService service, CancellationToken cancellationToken) =>
            service.CompleteAsync(id, request, IdempotencyKey(context), cancellationToken)).RequireAuthorization(ApiPolicies.Finance)
            .WithMetadata(new RequiresIdempotencyKey()).WithTags("Admin / Finance");
        api.MapPost("/admin/products/{id:guid}/scheduled-prices", (Guid id, ScheduledPriceInput request, ScheduledPriceService service, CancellationToken cancellationToken) =>
            service.ScheduleAsync(id, request, cancellationToken)).RequireAuthorization(ApiPolicies.Commerce).WithTags("Admin / Inventory");
        var stock = api.MapGroup("/admin/stock-batches").RequireAuthorization(ApiPolicies.Commerce).WithTags("Admin / Inventory");
        stock.MapGet("/{productId:guid}", (Guid productId, StockBatchService service, CancellationToken cancellationToken) => service.ListAsync(productId, cancellationToken));
        stock.MapPost("/", (StockBatchInput request, HttpContext httpContext, StockBatchService service, CancellationToken cancellationToken) =>
            service.ReceiveAsync(request, IdempotencyKey(httpContext), cancellationToken)).WithMetadata(new RequiresIdempotencyKey());
        stock.MapPost("/{id:guid}/quarantine", (Guid id, QuarantineBatchRequest request, StockBatchService service, CancellationToken cancellationToken) =>
            service.QuarantineAsync(id, request, cancellationToken));
    }
}


