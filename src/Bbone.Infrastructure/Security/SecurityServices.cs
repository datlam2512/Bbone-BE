using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Bbone.Infrastructure.Security;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "Bbone";
    public string Audience { get; set; } = "Bbone.Client";
    public string SigningKey { get; set; } = "";
    public int Minutes { get; set; } = 15;
}

public sealed class PasswordService : IPasswordService
{
    readonly PasswordHasher<User> hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 210000 }));

    public string Hash(User user, string password) => hasher.HashPassword(user, password);

    public bool Verify(User user, string password)
    {
        try
        {
            return hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public sealed class TokenIssuer(IOptions<JwtOptions> options, TimeProvider clock) : ITokenIssuer
{
    public string AccessToken(User u, Session s)
    {
        var o = options.Value;
        var now = clock.GetUtcNow().UtcDateTime;
        var token = new JwtSecurityToken(
            o.Issuer,
            o.Audience,
            [new Claim(JwtRegisteredClaimNames.Sub, u.Id.ToString()), new Claim("sid", s.Id.ToString()), new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))],
            now,
            now.AddMinutes(o.Minutes),
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.SigningKey)), SecurityAlgorithms.HmacSha256)
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string RandomToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    public string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed class CurrentActor(IHttpContextAccessor accessor, IBboneDb db) : IActor
{
    ClaimsPrincipal Principal => accessor.HttpContext?.User ?? new ClaimsPrincipal();
    public Guid UserId => Guid.TryParse(Principal.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
    public Guid SessionId => Guid.TryParse(Principal.FindFirstValue("sid"), out var id) ? id : Guid.Empty;
    public string Role => Principal.FindFirstValue(ClaimTypes.Role) ?? "";
    public string CorrelationId => accessor.HttpContext?.TraceIdentifier ?? "background";

    public bool Is(params string[] roles) => roles.Contains(Role);

    public async Task RequireClinicAsync(Guid clinicId, CancellationToken cancellationToken)
    {
        Guard.Against(
            !Is(Roles.Admin)
            && !await db.ClinicGrants.AnyAsync(x => x.UserId == UserId && x.ClinicId == clinicId, cancellationToken),
            "FORBIDDEN",
            "Không có quyền tại cơ sở.",
            403
        );
    }
}
