using System.Net;
using System.Text.Json;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Tests;

public sealed class SwaggerAndCompatibilityTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new(simulation: true);

    public Task InitializeAsync() => fixture.InitializeAsync();

    public Task DisposeAsync()
    {
        fixture.Dispose();
        return Task.CompletedTask;
    }

    private async Task<JsonDocument> DocumentAsync()
    {
        var response = await fixture.CreateClient().GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static JsonElement Path(JsonDocument document, string path) => document.RootElement.GetProperty("paths").EnumerateObject().Single(property => property.Name.TrimEnd('/') == path.TrimEnd('/'))
        .Value;

    [Fact]
    public async Task Swagger_ui_and_its_javascript_are_served_locally()
    {
        var client = fixture.CreateClient();
        var page = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("swagger-ui-bundle.js", await page.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/swagger-ui-bundle.js")).StatusCode);
    }

    [Fact]
    public async Task Swagger_exposes_bearer_authorization_only_on_protected_operations()
    {
        using var document = await DocumentAsync();
        var bearer = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        var profile = Path(document, "/api/v1/me").GetProperty("get");
        Assert.True(profile.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        foreach (var path in new[]
            {
                "/api/v1/auth/login",
                "/api/v1/webhooks/payments"
            }

        )
        {
            var operation = Path(document, path).GetProperty("post");
            Assert.True(!operation.TryGetProperty("security", out var security) || security.GetArrayLength() == 0);
        }
    }

    [Fact]
    public async Task Swagger_provides_the_required_idempotency_header_for_order_creation()
    {
        using var document = await DocumentAsync();
        var parameters = Path(document, "/api/v1/orders").GetProperty("post").GetProperty("parameters");
        var key = Assert.Single(parameters.EnumerateArray(), parameter => parameter.GetProperty("name").GetString() == "Idempotency-Key");
        Assert.Equal("header", key.GetProperty("in").GetString());
        Assert.True(key.GetProperty("required").GetBoolean());
    }

    [Fact]
    public async Task Refactoring_preserves_every_existing_route_and_http_method()
    {
        var expected = JsonSerializer.Deserialize<string[]>(await File.ReadAllTextAsync(System.IO.Path.Combine(AppContext.BaseDirectory, "Contracts", "api-v1.routes.json")))!;
        using var document = await DocumentAsync();
        var methods = new HashSet<string>(["get", "post", "put", "delete", "patch"]);
        var actual = document.RootElement.GetProperty("paths").EnumerateObject().SelectMany(path => path.Value.EnumerateObject().Where(operation => methods.Contains(operation.Name)).Select(operation => operation.Name.ToUpperInvariant() + " " + path.Name))
            .Order()
            .ToArray();
        Assert.All(expected, route => Assert.Contains(route, actual));
        Assert.Equal(actual.Length, actual.Distinct().Count());
    }

    [Fact]
    public void Moving_model_configuration_does_not_require_a_new_postgres_migration()
    {
        // Building the model and comparing the snapshot never opens this connection.
        using var database = new BboneDbContext(new DbContextOptionsBuilder<BboneDbContext>().UseNpgsql("Host=localhost;Database=model_check_only;Username=model_check_only")
                .Options);
        Assert.False(database.Database.HasPendingModelChanges());
    }
}

