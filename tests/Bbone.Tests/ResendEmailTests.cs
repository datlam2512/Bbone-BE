using System.Net;
using System.Text.Json;
using Bbone.Domain;
using Bbone.Infrastructure.Integrations;
using Microsoft.Extensions.Options;

namespace Bbone.Tests;

public sealed class ResendEmailTests
{
    sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
    static ResendOptions Config() => new() { ApiKey = "re_test_only", From = "BBONE <no-reply@example.test>", ClientBaseUrl = "https://bbone.example.test" };

    [Fact]
    public async Task Uses_fixed_endpoint_auth_and_stable_outbox_idempotency_key()
    {
        var id = Guid.NewGuid();
        var sends = 0;
        using var http = new HttpClient(new Handler(async request =>
        {
            sends++;
            Assert.Equal("https://api.resend.com/emails", request.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.Equal("re_test_only", request.Headers.Authorization.Parameter);
            Assert.Equal("bbone-email-" + id.ToString("N"), request.Headers.GetValues("Idempotency-Key").Single());
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.Equal("recipient@example.test", body.RootElement.GetProperty("to")[0].GetString());
            Assert.Equal("Verification link", body.RootElement.GetProperty("text").GetString());
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"id\":\"provider-id\"}") };
        }));
        var sender = new ResendEmailClient(http, Options.Create(Config()));
        await sender.SendAsync(id, new("recipient@example.test", "Verify", "Verification link"), default);
        await sender.SendAsync(id, new("recipient@example.test", "Verify", "Verification link"), default);
        Assert.Equal(2, sends); // Retries carry the same provider key.
    }

    [Fact]
    public async Task Never_reports_success_for_provider_failure_or_missing_credentials()
    {
        var calls = 0;
        using var http = new HttpClient(new Handler(_ => { calls++; return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)); }));
        var missing = new ResendEmailClient(http, Options.Create(new ResendOptions()));
        var disabled = await Assert.ThrowsAsync<BusinessException>(() => missing.SendAsync(Guid.NewGuid(), new("a@example.test", "Verify", "text"), default));
        Assert.Equal("EMAIL_NOT_CONFIGURED", disabled.Code);
        Assert.Equal(0, calls);
        var sender = new ResendEmailClient(http, Options.Create(Config()));
        var rejected = await Assert.ThrowsAsync<BusinessException>(() => sender.SendAsync(Guid.NewGuid(), new("a@example.test", "Verify", "text"), default));
        Assert.Equal("EMAIL_PROVIDER_REJECTED", rejected.Code);
    }

    [Theory]
    [InlineData("https://bbone.example.test", "Verify", false, "/xac-minh?")]
    [InlineData("https://bbone.example.test", "Reset", false, "/dat-lai-mat-khau?")]
    [InlineData("http://127.0.0.1:5173", "Verify", true, "/xac-minh?")]
    public void Verification_links_match_react_routes_and_encode_tokens(string origin, string purpose, bool dev, string route)
    {
        var url = IdentityEmailLinks.Create(origin, purpose, "a+b/?", dev);
        Assert.Contains(route, url);
        Assert.EndsWith("token=a%2Bb%2F%3F", url);
    }
    [Theory]
    [InlineData("http://bbone.example.test", true)]
    [InlineData("http://127.0.0.1:5173", false)]
    [InlineData("https://user:secret@bbone.example.test", false)]
    public void Refuses_insecure_public_and_credential_bearing_callback_urls(string origin, bool dev) =>
        Assert.Throws<BusinessException>(() => IdentityEmailLinks.Create(origin, "Verify", "test", dev));
}
