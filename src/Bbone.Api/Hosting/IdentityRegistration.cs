using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Bbone.Api.Hosting;

public static class IdentityRegistration
{
    public static void AddIdentityServices(this WebApplicationBuilder builder)
    {
        var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new();
        if (string.IsNullOrWhiteSpace(jwt.SigningKey) && builder.Environment.IsDevelopment())
        {
            jwt.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        }

        if (Encoding.UTF8.GetByteCount(jwt.SigningKey) < 48)
        {
            throw new InvalidOperationException("Jwt:SigningKey must contain at least 48 bytes. Use environment variables or secret store.");
        }

        builder.Services.Configure<JwtOptions>(o =>
            {
                o.SigningKey = jwt.SigningKey;
                o.Issuer = jwt.Issuer;
                o.Audience = jwt.Audience;
                o.Minutes = jwt.Minutes;
            });
        builder.Services.AddScoped<IActor, CurrentActor>();
        builder.Services.AddSingleton<IPasswordService, PasswordService>();
        builder.Services.AddSingleton<ITokenIssuer, TokenIssuer>();
        builder.Services.AddScoped<SessionJwtBearerEvents>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ClockSkew = TimeSpan.FromSeconds(20),
                    NameClaimType = "sub",
                    RoleClaimType = ClaimTypes.Role,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
                };
                o.EventsType = typeof(SessionJwtBearerEvents);
            });
        builder.Services.AddAuthorization(o =>
            {
                o.AddPolicy(ApiPolicies.Export, p => p.RequireClaim("permission", "Export"));
                o.AddPolicy(ApiPolicies.Admin, p => p.RequireRole(Roles.Admin));
                o.AddPolicy(ApiPolicies.Doctor, p => p.RequireRole(Roles.Doctor));
                o.AddPolicy(ApiPolicies.Commerce, p => p.RequireRole(Roles.Admin, Roles.Commerce));
                o.AddPolicy(ApiPolicies.Finance, p => p.RequireRole(Roles.Finance));
                o.AddPolicy(ApiPolicies.CommerceOrFinance, p => p.RequireRole(Roles.Admin, Roles.Commerce, Roles.Finance));
                o.AddPolicy(ApiPolicies.ClinicStaff, p => p.RequireRole(Roles.Admin, Roles.Receptionist, Roles.Doctor, Roles.ClinicManager));
                o.AddPolicy(ApiPolicies.ClinicManager, p => p.RequireRole(Roles.Admin, Roles.ClinicManager));
                o.AddPolicy(ApiPolicies.ContentStaff, p => p.RequireRole(Roles.Admin, Roles.Editor, Roles.Reviewer, Roles.Doctor));
                o.AddPolicy(ApiPolicies.Content, p => p.RequireRole(Roles.Admin, Roles.Editor, Roles.Doctor));
                o.AddPolicy(ApiPolicies.ContentReviewer, p => p.RequireRole(Roles.Reviewer, Roles.Doctor));
                o.AddPolicy(ApiPolicies.Reporting, p => p.RequireRole(Roles.Admin, Roles.ClinicManager, Roles.Finance));
            });
    }
}
