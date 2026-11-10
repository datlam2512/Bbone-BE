using Bbone.Application;
using Bbone.Domain;

namespace Bbone.Api.Routing;

/// <summary>Browser credentials stay in a host-only HttpOnly cookie. Native token endpoints remain compatible.</summary>
public static class BrowserSessionEndpoints
{
    public const string CookieName = "bbone.refresh";
    private const string CookiePath = "/api/v1/auth/browser";
    private static CookieOptions Options(HttpContext context, IWebHostEnvironment environment, DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true, Secure = context.Request.IsHttps || (!environment.IsDevelopment() && !environment.IsEnvironment("Testing")),
        SameSite = SameSiteMode.Strict, Path = CookiePath, IsEssential = true, Expires = expires
    };
    private static void CheckOrigin(HttpContext context, IConfiguration configuration)
    {
        var origin = context.Request.Headers.Origin.ToString();
        var sameOrigin = context.Request.Scheme + "://" + context.Request.Host;
        var allowed = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        Guard.Against(string.IsNullOrEmpty(origin) || (origin != sameOrigin && !allowed.Contains(origin, StringComparer.OrdinalIgnoreCase)),
            "INVALID_ORIGIN", "Nguồn yêu cầu không được phép.", 403);
        context.Response.Headers.CacheControl = "no-store";
    }
    public static void Map(RouteGroupBuilder api)
    {
        var browser = api.MapGroup("/auth/browser").WithTags("Browser sessions");
        browser.MapPost("/login", async (LoginRequest request, HttpContext context, IConfiguration configuration, IWebHostEnvironment environment,
            IdentityService service, CancellationToken cancellationToken) => {
            CheckOrigin(context, configuration);
            var pair = await service.LoginAsync(request, cancellationToken);
            context.Response.Cookies.Append(CookieName, pair.RefreshToken, Options(context, environment, new DateTimeOffset(DateTime.SpecifyKind(pair.RefreshExpiresAt, DateTimeKind.Utc))));
            return Results.Ok(new { pair.AccessToken, pair.RefreshExpiresAt, CookieSession = true });
        }).RequireRateLimiting("auth");
        browser.MapPost("/refresh", async (HttpContext context, IConfiguration configuration, IWebHostEnvironment environment,
            IdentityService service, CancellationToken cancellationToken) => {
            CheckOrigin(context, configuration);
            var raw = context.Request.Cookies[CookieName];
            if (string.IsNullOrEmpty(raw)) return Results.Unauthorized();
            try {
                var pair = await service.RefreshBrowserAsync(raw, cancellationToken);
                context.Response.Cookies.Append(CookieName, pair.RefreshToken, Options(context, environment, new DateTimeOffset(DateTime.SpecifyKind(pair.RefreshExpiresAt, DateTimeKind.Utc))));
                return Results.Ok(new { pair.AccessToken, pair.RefreshExpiresAt, CookieSession = true });
            } catch (BusinessException exception) when (exception.Status == 401) {
                context.Response.Cookies.Delete(CookieName, Options(context, environment));
                throw;
            }
        }).RequireRateLimiting("browser-session");
        browser.MapPost("/logout", async (HttpContext context, IConfiguration configuration, IWebHostEnvironment environment,
            IdentityService service, CancellationToken cancellationToken) => {
            CheckOrigin(context, configuration);
            await service.LogoutBrowserAsync(context.Request.Cookies[CookieName], cancellationToken);
            context.Response.Cookies.Delete(CookieName, Options(context, environment));
            return Results.NoContent();
        }).RequireRateLimiting("browser-session");
    }
}
