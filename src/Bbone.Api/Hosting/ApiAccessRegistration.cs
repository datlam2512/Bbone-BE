using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

namespace Bbone.Api.Hosting;

public static class ApiAccessRegistration
{
    public static void AddApiAccessServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = 429;
                o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext => RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.User.FindFirstValue("sub") ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 300,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }
                ));
                o.AddPolicy("browser-session", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit=60,Window=TimeSpan.FromMinutes(1),QueueLimit=0 }));
                o.AddPolicy(
                    "auth",
                    httpContext => RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 15,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        }
                    )
                );
                // Each chat message runs a model generation: keep it far below the global API limit.
                o.AddPolicy("health-assistant", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.User.FindFirstValue("sub") ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 8, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
                o.AddPolicy(
                    "webhooks",
                    httpContext => RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 120,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        }
                    )
                );
            });
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
            {
                if (origins.Length > 0)
                {
                    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
                }
            }));
        var trustedProxies = builder.Configuration.GetSection("Forwarding:KnownProxies").Get<string[]>() ?? [];
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
            {
                o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                o.ForwardLimit = 1;
                foreach (var address in trustedProxies)
                {
                    o.KnownProxies.Add(System.Net.IPAddress.Parse(address));
                }
            });
    }
}
