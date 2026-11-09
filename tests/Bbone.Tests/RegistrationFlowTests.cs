using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bbone.Application;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bbone.Tests;

public sealed class RegistrationFlowTests : IAsyncLifetime
{
    readonly ApiFixture fixture = new();
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }

    [Fact]
    public async Task New_customer_must_verify_before_login_and_can_access_real_profile_after_verification()
    {
        var email = Guid.NewGuid().ToString("N") + "@example.test";
        const string password = "Registration-test-password-123!";
        var client = fixture.CreateClient();
        var registration = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(email, password, "Registration Test", "0900000000", "1.0"));
        Assert.Equal(HttpStatusCode.Accepted, registration.StatusCode);
        var unverified = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.Forbidden, unverified.StatusCode);

        string token;
        using (var scope = fixture.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var user = await database.Users.SingleAsync(x => x.Email == email);
            Assert.False(user.Verified);
            Assert.NotEqual(password, user.PasswordHash);
            Assert.Equal("Customer", user.Role);
            var job = await database.OutboxMessages.SingleAsync(x => x.Kind == "Identity");
            using var content = JsonDocument.Parse(scope.ServiceProvider.GetRequiredService<ISecretCipher>().Unprotect(job.Payload));
            token = content.RootElement.GetProperty("token").GetString()!;
        }
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/auth/verify", new { token })).StatusCode);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var pair = (await login.Content.ReadFromJsonAsync<TokenPair>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", pair.AccessToken);
        var profile = (await client.GetFromJsonAsync<UserView>("/api/v1/me"))!;
        Assert.Equal(email, profile.Email);
        Assert.True(profile.Verified);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/auth/verify", new { token })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/v1/auth/logout", null)).StatusCode);
    }
}
