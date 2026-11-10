using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bbone.Domain;

namespace Bbone.Tests;

public sealed class AdminCouponTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new();
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }

    [Fact]
    public async Task Commerce_can_list_and_disable_coupon_without_rewriting_redemptions_and_stale_state_is_rejected()
    {
        var client = await fixture.ClientAsync(await fixture.UserAsync(Roles.Commerce));
        var created = await client.PostAsJsonAsync("/api/v1/admin/coupons", new {
            code = "WELCOME", discount = 25000, minimumSubtotal = 100000, limit = 10,
            expiresAt = DateTime.UtcNow.AddDays(7)
        });
        created.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("id").GetGuid();
        var version = body.RootElement.GetProperty("version").GetGuid();
        using var list = JsonDocument.Parse(await client.GetStringAsync("/api/v1/admin/coupons?size=20"));
        Assert.Equal(1, list.RootElement.GetProperty("total").GetInt32());
        var changed = await client.PutAsJsonAsync($"/api/v1/admin/coupons/{id}/state", new { version, active = false });
        changed.EnsureSuccessStatusCode();
        var stored = await fixture.GetAsync<Coupon>(id);
        Assert.False(stored.Active);
        Assert.Equal(25000, stored.Discount);
        Assert.Equal(0, stored.Used);
        Assert.NotEqual(version, stored.Version);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/v1/admin/coupons/{id}/state", new { version, active = true })).StatusCode);
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Finance)]
    public async Task Non_commerce_roles_cannot_read_or_change_coupon_configuration(string role)
    {
        var client = await fixture.ClientAsync(await fixture.UserAsync(role));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/coupons")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/v1/admin/coupons/{Guid.NewGuid()}/state", new { version = Guid.NewGuid(), active = false })).StatusCode);
    }
}
