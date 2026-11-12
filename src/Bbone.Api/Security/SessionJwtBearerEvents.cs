using System.Security.Claims;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Api;
/// <summary>
/// JWT proves token integrity. The database check also enforces logout, account locks,
/// current role membership and MFA immediately, rather than waiting for token expiry.
/// </summary>
public sealed class SessionJwtBearerEvents(IBboneDb database, IOptions<BusinessOptions> businessOptions, TimeProvider timeProvider) : JwtBearerEvents
{
    public override async Task TokenValidated(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        if (!Guid.TryParse(principal.FindFirstValue("sub"), out var userId)
            || !Guid.TryParse(principal.FindFirstValue("sid"), out var sessionId))
        {
            context.Fail("Invalid session");
            return;
        }

        var cancellationToken = context.HttpContext.RequestAborted;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        // One joined read replaces the former separate user/session round trips.
        var sessionIdentity = await (
            from session in database.Sessions.AsNoTracking()
            join user in database.Users.AsNoTracking() on session.UserId equals user.Id
            where session.Id == sessionId && user.Id == userId && session.RevokedAt == null && session.ExpiresAt > now
            && user.Active
            && user.Verified
            select new
            {
                user.Role,
                user.MfaEnabled,
                user.CanExport,
                session.RoleContext
            }

        ).SingleOrDefaultAsync(cancellationToken);
        if (sessionIdentity is null)
        {
            context.Fail("Revoked session");
            return;
        }

        var account = sessionIdentity;
        var activeRole = string.IsNullOrEmpty(sessionIdentity.RoleContext) ? account.Role : sessionIdentity.RoleContext;
        if (activeRole != account.Role
            && !await database.UserRoles.AnyAsync(assignment => assignment.UserId == userId && assignment.Role == activeRole, cancellationToken))
        {
            context.Fail("Role context revoked");
            return;
        }

        var requiresMfa = businessOptions.Value.RequireMfaForPrivilegedUsers
        && account.Role != Roles.Admin && activeRole != Roles.Admin
        && (account.Role != Roles.Customer || activeRole != Roles.Customer);
        if (requiresMfa && !account.MfaEnabled)
        {
            context.Fail("MFA required");
            return;
        }

        var identity = (ClaimsIdentity)principal.Identity!;
        identity.AddClaim(new Claim(ClaimTypes.Role, activeRole));
        if (account.CanExport)
        {
            identity.AddClaim(new Claim("permission", "Export"));
        }
    }
}
