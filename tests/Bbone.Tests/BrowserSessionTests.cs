using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bbone.Domain;

namespace Bbone.Tests;
public sealed class BrowserSessionTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new();
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() {fixture.Dispose();return Task.CompletedTask;}
    private HttpClient Browser() {var client = fixture.CreateClient();client.DefaultRequestHeaders.Add("Origin","http://localhost");return client;}
    [Fact]
    public async Task Browser_session_restores_without_exposing_refresh_secret_and_logout_revokes_all_its_access_tokens()
    {
        var user = await fixture.UserAsync();
        var client = Browser();
        var login = await client.PostAsJsonAsync("/api/v1/auth/browser/login",new {user.Email,password="Test-password-123456!"});
        login.EnsureSuccessStatusCode();
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly",cookie,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict",cookie,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth/browser",cookie,StringComparison.OrdinalIgnoreCase);
        using var pair = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        Assert.False(pair.RootElement.TryGetProperty("refreshToken",out _));
        var access = pair.RootElement.GetProperty("accessToken").GetString();
        var refresh = await client.PostAsync("/api/v1/auth/browser/refresh",null);
        refresh.EnsureSuccessStatusCode();
        using var next = JsonDocument.Parse(await refresh.Content.ReadAsStringAsync());
        Assert.False(next.RootElement.TryGetProperty("refreshToken",out _));
        // Another tab's access token remains usable after the refresh secret rotates.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",access);
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await client.PostAsync("/api/v1/auth/browser/logout",null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.PostAsync("/api/v1/auth/browser/refresh",null)).StatusCode);
    }
    [Fact]
    public async Task Browser_endpoints_reject_foreign_origin_and_locked_account_cannot_restore()
    {
        var user = await fixture.UserAsync();
        var client = Browser();
        client.DefaultRequestHeaders.Remove("Origin");client.DefaultRequestHeaders.Add("Origin","https://untrusted.example");
        Assert.Equal(HttpStatusCode.Forbidden,(await client.PostAsJsonAsync("/api/v1/auth/browser/login",new {user.Email,password="Test-password-123456!"})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.PostAsync("/api/v1/auth/browser/refresh",null)).StatusCode);
        client.DefaultRequestHeaders.Remove("Origin");client.DefaultRequestHeaders.Add("Origin","http://localhost");
        (await client.PostAsJsonAsync("/api/v1/auth/browser/login",new {user.Email,password="Test-password-123456!"})).EnsureSuccessStatusCode();
        await fixture.SetAsync<User>(user.Id,u=>u.Active=false);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.PostAsync("/api/v1/auth/browser/refresh",null)).StatusCode);
    }
}
