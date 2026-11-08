using Bbone.Application;

namespace Bbone.Api.Routing;

public static class AccountSecurityEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var me = api.MapGroup("/me").RequireAuthorization().WithTags("Account / Security");
        me.MapPost("/contact-changes", (ContactChangeInput request, AccountSecurityService service, CancellationToken cancellationToken) =>
            service.ChangeContactAsync(request, cancellationToken));
        me.MapPost("/contact-changes/confirm", async (ContactConfirmInput request, AccountSecurityService service, CancellationToken cancellationToken) =>
        { await service.ConfirmAsync(request, cancellationToken); return Results.NoContent(); });
        me.MapGet("/self-reported-health", (AccountSecurityService service, CancellationToken cancellationToken) => service.SelfHealthAsync(cancellationToken));
        me.MapPut("/self-reported-health", (SelfHealthInput request, AccountSecurityService service, CancellationToken cancellationToken) =>
            service.SaveHealthAsync(request, cancellationToken));
        me.MapPost("/data-export", (Reauthentication request, AccountSecurityService service, CancellationToken cancellationToken) =>
            service.ExportAsync(request, cancellationToken));
        me.MapPost("/close-account", (CloseAccountInput request, AccountSecurityService service, CancellationToken cancellationToken) =>
            service.CloseAsync(request, cancellationToken));
        me.MapGet("/notification-preferences", (NotificationSettingsService service, CancellationToken cancellationToken) => service.GetAsync(cancellationToken));
        me.MapPut("/notification-preferences", (PreferenceInput request, NotificationSettingsService service, CancellationToken cancellationToken) =>
            service.SaveAsync(request, cancellationToken));
        me.MapPost("/devices", (DeviceInput request, NotificationSettingsService service, CancellationToken cancellationToken) =>
            service.RegisterAsync(request, cancellationToken));
        me.MapDelete("/devices/{id:guid}", async (Guid id, NotificationSettingsService service, CancellationToken cancellationToken) =>
        { await service.RemoveAsync(id, cancellationToken); return Results.NoContent(); });
    }
}
