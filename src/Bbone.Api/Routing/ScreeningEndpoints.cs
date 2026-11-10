using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class ScreeningEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/screening/check/definitions/{region}", (string region) => SymptomCheckService.Definition(region)).WithTags("Symptom guidance");
        api.MapPost("/screening/check/assess", (SymptomCheckInput request, SymptomCheckService service) => service.Assess(request)).WithTags("Symptom guidance");
        api.MapPost("/screening/check/results", (SaveSymptomCheckInput request, HttpContext httpContext, SymptomCheckService service, CancellationToken cancellationToken) =>
            service.SaveAsync(request, IdempotencyKey(httpContext), cancellationToken)).RequireAuthorization().WithMetadata(new RequiresIdempotencyKey());
        api.MapGet("/screening/check/results", (int? page, int? size, SymptomCheckService service, CancellationToken cancellationToken) =>
            service.HistoryAsync(Pagination(page, size), cancellationToken)).RequireAuthorization();

        api.MapGet(
            "/screening/definitions/{region}",
            (string region, CareService service, CancellationToken cancellationToken) => service.DefinitionAsync(region, cancellationToken)
        )
            .WithTags("Screening");

        api.MapPost(
            "/screening/results",
            (ScreeningSubmit request, HttpContext httpContext, CareService service, CancellationToken cancellationToken) => service.SubmitAsync(request, IdempotencyKey(httpContext), cancellationToken)
        )
            .RequireAuthorization()
            .WithMetadata(new RequiresIdempotencyKey());

        api.MapGet(
            "/screening/results",
            (int? page, int? size, CareService service, CancellationToken cancellationToken) => service.HistoryAsync(Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization();
    }
}
