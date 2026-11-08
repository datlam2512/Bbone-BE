using System.Net;

namespace Bbone.Tests;

public sealed class QueryEfficiencyTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new(recordCommands: true);

    public Task InitializeAsync() => fixture.InitializeAsync();

    public Task DisposeAsync()
    {
        fixture.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Empty_product_page_uses_only_the_count_query()
    {
        var client = fixture.CreateClient();
        fixture.Counter.Start();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/products")).StatusCode);
        Assert.Single(fixture.Counter.Queries);
    }

    [Fact]
    public async Task Profile_uses_one_auth_query_and_one_profile_query_without_loading_passwords()
    {
        var user = await fixture.UserAsync();
        var client = await fixture.ClientAsync(user);
        fixture.Counter.Start();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/me/")).StatusCode);
        Assert.Equal(2, fixture.Counter.Queries.Count);
        foreach (var sql in fixture.Counter.Queries)
        {
            Assert.DoesNotContain("PasswordHash", sql, StringComparison.Ordinal);
            Assert.DoesNotContain("MfaSecret", sql, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Multi_product_quote_loads_products_in_one_batch()
    {
        var user = await fixture.UserAsync();
        var client = await fixture.ClientAsync(user);
        for (var index = 0; index < 3; index++)
        {
            var product = await fixture.ProductAsync();
            var response = await System.Net.Http.Json.HttpClientJsonExtensions.PutAsJsonAsync(client, "/api/v1/cart/items", new
                {
                    productId = product.Id,
                    quantity = 1
                });
            response.EnsureSuccessStatusCode();
        }

        fixture.Counter.Start();
        var quote = await client.GetAsync("/api/v1/cart/quote");
        Assert.Equal(HttpStatusCode.OK, quote.StatusCode);
        // One auth read, one cart read, one product batch, one lot availability read and one runtime-policy read, independent of product count.
        Assert.Equal(5, fixture.Counter.Queries.Count);
        using var body = System.Text.Json.JsonDocument.Parse(await quote.Content.ReadAsStringAsync());
        Assert.Equal(330000, body.RootElement.GetProperty("total").GetInt64());
    }
}


