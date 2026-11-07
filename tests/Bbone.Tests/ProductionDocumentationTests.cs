using System.Net;
using Bbone.Infrastructure.Background;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace Bbone.Tests;

public sealed class ProductionDocumentationTests
{
    [Fact]
    public async Task Production_does_not_expose_swagger_or_openapi()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("Jwt:SigningKey", "test-only-production-host-key-with-at-least-forty-eight-bytes-xxxxxxxxxxxx");
                builder.UseSetting("DataProtection:KeyPath", Path.Combine(Path.GetTempPath(), "bbone-prod-doc-test-" + Guid.NewGuid()));
                builder.UseSetting("Database:Provider", "Postgres");
                builder.UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1;Database=unused;Username=unused;Timeout=1");
                builder.UseSetting("Payments:Mode", "Disabled");
                builder.ConfigureTestServices(services =>
                    {
                        var worker = services.SingleOrDefault(descriptor => descriptor.ImplementationType == typeof(MaintenanceWorker));
                        if (worker is not null)

                        {
                            services.Remove(worker);
                        }
                    });
            });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/index.html")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
    }
}
