using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class AdminCatalogEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin / Catalog").RequireAuthorization();

        admin.MapPost(
            "/clinics",
            (ClinicInput request, CatalogService service, CancellationToken cancellationToken) => service.SaveClinicAsync(null, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapPut(
            "/clinics/{id:guid}",
            (Guid id, ClinicInput request, CatalogService service, CancellationToken cancellationToken) => service.SaveClinicAsync(id, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapPost(
            "/services",
            (ServiceInput request, CatalogService service, CancellationToken cancellationToken) => service.SaveServiceAsync(null, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ClinicManager);

        admin.MapPut(
            "/services/{id:guid}",
            (Guid id, ServiceInput request, CatalogService service, CancellationToken cancellationToken) => service.SaveServiceAsync(id, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ClinicManager);

        admin.MapPost(
            "/products",
            (ProductInput request, CatalogService service, CancellationToken cancellationToken) => service.SaveProductAsync(null, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapPut(
            "/products/{id:guid}",
            (Guid id, ProductInput request, CatalogService service, CancellationToken cancellationToken) => service.SaveProductAsync(id, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapPost(
            "/products/{id:guid}/stock",
            (
                Guid id,
                StockRequest request,
                HttpContext httpContext,
                CatalogService service,
                CancellationToken cancellationToken
            ) => service.AdjustStockAsync(id, request.Delta, request.Reason, request.Version, IdempotencyKey(httpContext), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce)
            .WithMetadata(new RequiresIdempotencyKey());

        admin.MapGet("/coupons", (int? page, int? size, AdminReadQueries queries, CancellationToken cancellationToken) =>
            queries.CouponsAsync(Pagination(page, size), cancellationToken)).RequireAuthorization(ApiPolicies.Commerce);
        admin.MapPut("/coupons/{id:guid}/state", (Guid id, CouponStateInput request, AdminService service, CancellationToken cancellationToken) =>
            service.SetCouponStateAsync(id, request, cancellationToken)).RequireAuthorization(ApiPolicies.Commerce);

        admin.MapPost(
            "/coupons",
            (CouponInput request, AdminService service, CancellationToken cancellationToken) => service.CreateCouponAsync(request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapGet(
            "/products",
            async (int? page, int? size, bool? includeDirectory, AdminReadQueries queries, CancellationToken cancellationToken) =>
            {
                var pagination = Pagination(page, size ?? 10);
                return includeDirectory == true
                    ? Results.Ok(await queries.ProductDirectoryPageAsync(pagination, cancellationToken))
                    : Results.Ok(await queries.ProductsAsync(pagination, cancellationToken));
            }
        )
            .RequireAuthorization(ApiPolicies.Commerce);

        admin.MapGet(
            "/clinics",
            async (int? page, int? size, bool? includeDirectory, AdminReadQueries queries, CancellationToken cancellationToken) =>
            {
                var pagination = Pagination(page, size ?? 10);
                return includeDirectory == true
                    ? Results.Ok(await queries.ClinicDirectoryPageAsync(pagination, cancellationToken))
                    : Results.Ok(await queries.ClinicsAsync(pagination, cancellationToken));
            }
        )
            .RequireAuthorization(ApiPolicies.Admin);

        admin.MapGet(
            "/services",
            (Guid clinicId, int? page, int? size, AdminReadQueries queries, CancellationToken cancellationToken) => queries.ServicesAsync(clinicId, Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ClinicManager);
    }
}
