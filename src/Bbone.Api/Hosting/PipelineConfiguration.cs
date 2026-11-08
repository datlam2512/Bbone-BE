using System.Text;
using Bbone.Api.Documentation;

namespace Bbone.Api.Hosting;

public static class PipelineConfiguration
{
    /// <summary>Thứ tự này bảo đảm JWT và role context được xác thực trước khi áp chính sách route.</summary>

    public static void UseBbonePipeline(this WebApplication app)
    {
        var trustedProxies = app.Configuration.GetSection("Forwarding:KnownProxies").Get<string[]>() ?? [];
        app.UseExceptionHandler();
        if (trustedProxies.Length > 0)
        {
            app.UseForwardedHeaders();
        }

        if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.Use(async (httpContext, next) =>
            {
                var provided = httpContext.Request.Headers["X-Correlation-ID"].ToString();
                if (provided.Length is > 0 and <= 64 && provided.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
                {
                    httpContext.TraceIdentifier = provided;
                }

                httpContext.Response.Headers["X-Correlation-ID"] = httpContext.TraceIdentifier;
                httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
                httpContext.Response.Headers["Cache-Control"] = "no-store";
                if (httpContext.Request.Path.StartsWithSegments("/api/v1/webhooks"))
                {
                    httpContext.Request.EnableBuffering();
                    using var reader = new StreamReader(httpContext.Request.Body, Encoding.UTF8, leaveOpen: true);
                    httpContext.Items["WebhookBody"] = await reader.ReadToEndAsync(httpContext.RequestAborted);
                    httpContext.Request.Body.Position = 0;
                }

                await next();
            });
        app.UseCors();
        // Only public catalogue media belongs in wwwroot; private evidence stays outside it.
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
    }

    public static void MapBboneRoutes(this WebApplication app)
    {
        app.MapBboneDocumentation();

        app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }));
        app.MapHealthChecks("/health/ready");
        app.MapBbone();
        if (app.Configuration["Delivery:Mode"] == "Simulation") app.MapDeliverySimulation();
        app.MapReports();
        if (app.Configuration["Payments:Mode"] == "VietQrSimulation")
        {
            app.MapSimulation();
        }
    }
}


