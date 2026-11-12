using Bbone.Application;

namespace Bbone.Api.Routing;

public static class ExternalIdentityEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var login = api.MapGroup("/auth/external").RequireRateLimiting("auth").WithTags("Identity / External");
        login.MapPost("/{provider}/challenge", (string provider, ExternalLoginService service, CancellationToken cancellationToken) =>
            service.ChallengeAsync(provider, false, cancellationToken));
        login.MapPost("/{provider}/login", (string provider, ExternalLoginInput request, ExternalLoginService service, CancellationToken cancellationToken) =>
            service.LoginAsync(provider, request, cancellationToken));
        var link = api.MapGroup("/me/external-identities").RequireRateLimiting("auth").RequireAuthorization().WithTags("Account / Security");
        link.MapPost("/{provider}/challenge", (string provider, ExternalLoginService service, CancellationToken cancellationToken) =>
            service.ChallengeAsync(provider, true, cancellationToken));
        link.MapPost("/{provider}/unlink", async (string provider, Reauthentication request, ExternalLoginService service, CancellationToken cancellationToken) =>
        { await service.UnlinkAsync(provider, request, cancellationToken); return Results.NoContent(); });
        api.MapPost("/admin/staff-invitations", (StaffInvitationInput request, StaffInvitationService service, CancellationToken cancellationToken) => service.InviteAsync(request, cancellationToken))
            .RequireAuthorization(ApiPolicies.Admin).WithTags("Admin / Accounts");
        api.MapPost("/auth/invitations/enroll", async (InvitationEnrollmentInput request, StaffInvitationService service, CancellationToken cancellationToken) => {
            var enrollment = await service.EnrollAsync(request,cancellationToken);
            if (!enrollment.RequiresMfa) return Results.Ok(new { enrollment.RequiresMfa });
            using var data = QRCoder.QRCodeGenerator.GenerateQrCode(enrollment.Uri,QRCoder.QRCodeGenerator.ECCLevel.Q);
            using var renderer = new QRCoder.SvgQRCode(data);
            return Results.Ok(new {enrollment.Secret,enrollment.Uri,enrollment.RequiresMfa,QrSvg=renderer.GetGraphic(5)});
        }).RequireRateLimiting("auth").WithTags("Identity");
        api.MapPost("/auth/invitations/accept", async (InvitationAcceptInput request, StaffInvitationService service, CancellationToken cancellationToken) =>
        { await service.AcceptAsync(request, cancellationToken); return Results.NoContent(); }).RequireRateLimiting("auth").WithTags("Identity");
        link.MapPost("/{provider}/link", async (string provider, ExternalLinkInput request, ExternalLoginService service, CancellationToken cancellationToken) =>
        { await service.LinkAsync(provider, request, cancellationToken); return Results.NoContent(); });
    }
}



