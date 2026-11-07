using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class IdentityEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Identity").RequireRateLimiting("auth");

        auth.MapPost(
            "/register",
            async (RegisterRequest request, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.RegisterAsync(request, cancellationToken);
                return Results.Accepted(value: new { message = "Nếu thông tin hợp lệ, hướng dẫn xác minh sẽ được gửi qua kênh đã cấu hình." });
            }
        );

        auth.MapPost(
            "/login",
            (LoginRequest request, IdentityService service, CancellationToken cancellationToken) => service.LoginAsync(request, cancellationToken)
        );

        auth.MapPost(
            "/verify",
            async (TokenRequest request, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.VerifyAsync(request.Token, cancellationToken);
                return Results.NoContent();
            }
        );

        auth.MapPost(
            "/resend-verification",
            async (EmailRequest request, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.RequestTokenAsync(request.Email, "Verify", cancellationToken);
                return Results.Accepted();
            }
        );

        auth.MapPost(
            "/forgot-password",
            async (EmailRequest request, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.RequestTokenAsync(request.Email, "Reset", cancellationToken);
                return Results.Accepted();
            }
        );

        auth.MapPost(
            "/reset-password",
            async (PasswordResetRequest request, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.ResetAsync(request.Token, request.Password, cancellationToken);
                return Results.NoContent();
            }
        );

        auth.MapPost(
            "/refresh",
            (TokenRequest request, IdentityService service, CancellationToken cancellationToken) => service.RefreshAsync(request.Token, cancellationToken)
        );

        auth.MapPost(
            "/logout",
            async (bool? all, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.LogoutAsync(all ?? false, cancellationToken);
                return Results.NoContent();
            }
        )
            .RequireAuthorization();

        auth.MapPost(
            "/change-password",
            async (PasswordChangeRequest request, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.ChangePasswordAsync(request.CurrentPassword, request.NewPassword, cancellationToken);
                return Results.NoContent();
            }
        )
            .RequireAuthorization();

        auth.MapGet("/roles", (IdentityService service, CancellationToken cancellationToken) => service.RolesAsync(cancellationToken))
            .RequireAuthorization();

        auth.MapPost(
            "/role-context",
            (RoleContextRequest request, IdentityService service, CancellationToken cancellationToken) => service.SwitchRoleAsync(request.Role, cancellationToken)
        )
            .RequireAuthorization();

        auth.MapPost(
            "/mfa/enroll",
            (MfaStart request, IdentityService service, CancellationToken cancellationToken) => service.BeginMfaAsync(request.Password, cancellationToken)
        )
            .RequireAuthorization();

        auth.MapPost(
            "/mfa/confirm",
            async (MfaConfirm request, IdentityService service, CancellationToken cancellationToken) =>
            {
                await service.ConfirmMfaAsync(request.Code, cancellationToken);
                return Results.NoContent();
            }
        )
            .RequireAuthorization();
    }
}
