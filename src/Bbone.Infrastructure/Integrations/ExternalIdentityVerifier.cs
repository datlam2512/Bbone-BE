using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Bbone.Infrastructure.Integrations;

public sealed class ExternalIdentityOptions
{
    public string[] GoogleClientIds { get; set; } = [];
    public string[] AppleClientIds { get; set; } = [];
}

/// <summary>Only fixed provider metadata is trusted. No token-supplied jwks_uri or issuer is fetched.</summary>
public sealed class ExternalIdentityVerifier(IOptions<ExternalIdentityOptions> options) : IExternalIdentityVerifier
{
    private readonly ConcurrentDictionary<string, ConfigurationManager<OpenIdConnectConfiguration>> managers = new();
    public bool Available(string provider) => provider switch
    {
        "google" => options.Value.GoogleClientIds.Length > 0,
        "apple" => options.Value.AppleClientIds.Length > 0,
        _ => false
    };

    public async Task<ExternalIdentityClaims> VerifyAsync(string provider, string idToken, string expectedNonce, CancellationToken cancellationToken)
    {
        Guard.Against(!Available(provider), "EXTERNAL_LOGIN_NOT_CONFIGURED", "Đăng nhập ngoài chưa được cấu hình.", 503);
        Guard.Against(idToken.Length > 20000, "INVALID_ID_TOKEN", "ID token không hợp lệ.", 401);
        var metadata = provider == "google" ? "https://accounts.google.com/.well-known/openid-configuration" :
            "https://appleid.apple.com/.well-known/openid-configuration";
        var manager = managers.GetOrAdd(provider, _ => new ConfigurationManager<OpenIdConnectConfiguration>(metadata,
            new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = true }));
        var configuration = await manager.GetConfigurationAsync(cancellationToken);
        var parameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true, IssuerSigningKeys = configuration.SigningKeys,
            ValidateIssuer = true,
            ValidIssuers = provider == "google" ? ["https://accounts.google.com", "accounts.google.com"] : ["https://appleid.apple.com"],
            ValidateAudience = true,
            ValidAudiences = provider == "google" ? options.Value.GoogleClientIds : options.Value.AppleClientIds,
            ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true,
            ClockSkew = TimeSpan.FromSeconds(30), ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
        };
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false, MaximumTokenSizeInBytes = 20000 };
        System.Security.Claims.ClaimsPrincipal principal;
        try { principal = handler.ValidateToken(idToken, parameters, out _); }
        catch (SecurityTokenSignatureKeyNotFoundException)
        {
            manager.RequestRefresh();
            throw new BusinessException("IDENTITY_KEYS_REFRESHING", "Khóa đăng nhập đang được cập nhật, vui lòng thử lại.", 503);
        }
        catch (SecurityTokenException) { throw new BusinessException("INVALID_ID_TOKEN", "ID token không hợp lệ.", 401); }
        Guard.Against(principal.FindFirst("nonce")?.Value != expectedNonce, "INVALID_NONCE", "Phiên đăng nhập không khớp.", 401);
        var subject = Guard.Text(principal.FindFirst("sub")?.Value, "Định danh nhà cung cấp", 255);
        var verified = string.Equals(principal.FindFirst("email_verified")?.Value, "true", StringComparison.OrdinalIgnoreCase);
        return new(subject, principal.FindFirst("email")?.Value, verified, principal.FindFirst("name")?.Value ?? "");
    }
}
