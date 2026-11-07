using Bbone.Application;

namespace Bbone.Api.Routing;

internal static class EndpointSupport
{
    internal static PageRequest Pagination(int? page, int? size) => new(page ?? 1, size ?? 20);

    internal static string IdempotencyKey(HttpContext context) => context.Request.Headers["Idempotency-Key"].ToString();
}

/// <summary>Documentation metadata only. ApplicationOperations validates the key inside the transaction.</summary>
public sealed record RequiresIdempotencyKey;
