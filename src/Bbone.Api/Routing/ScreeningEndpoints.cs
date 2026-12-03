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

        // AI chat on top of the questionnaire. Anonymous like /assess; nothing is stored.
        api.MapGet("/screening/assistant/status", (HealthAssistantService service) => new { available = service.Available, disclaimer = HealthAssistantService.Disclaimer, dataNotice = service.DataNotice })
            .WithTags("Symptom assistant");
        api.MapPost("/screening/assistant/messages", (HealthAssistantInput request, HealthAssistantService service, CancellationToken cancellationToken) =>
            service.ReplyAsync(request, cancellationToken))
            .RequireRateLimiting("health-assistant")
            .WithTags("Symptom assistant");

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
