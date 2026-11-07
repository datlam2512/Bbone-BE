using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class AccountEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var me = api.MapGroup("/me").WithTags("Account").RequireAuthorization();

        me.MapGet("/", (IdentityService service, CancellationToken cancellationToken) => service.MeAsync(cancellationToken));

        me.MapPut(
            "/",
            (ProfileRequest request, IdentityService service, CancellationToken cancellationToken) => service.UpdateAsync(request.Name, request.Phone, request.DateOfBirth, request.Version, cancellationToken)
        );

        me.MapGet("/consents", (AccountService service, CancellationToken cancellationToken) => service.ConsentsAsync(cancellationToken));

        me.MapPost(
            "/consents",
            (ConsentRequest request, AccountService service, CancellationToken cancellationToken) => service.ConsentAsync(request.Purpose, request.PolicyVersion, request.Granted, cancellationToken)
        );

        me.MapGet("/addresses", (AccountService service, CancellationToken cancellationToken) => service.AddressesAsync(cancellationToken));

        me.MapPost(
            "/addresses",
            (AddressInput request, AccountService service, CancellationToken cancellationToken) => service.SaveAddressAsync(null, request, cancellationToken)
        );

        me.MapPut(
            "/addresses/{id:guid}",
            (Guid id, AddressInput request, AccountService service, CancellationToken cancellationToken) => service.SaveAddressAsync(id, request, cancellationToken)
        );

        me.MapDelete(
            "/addresses/{id:guid}",
            async (Guid id, Guid version, AccountService service, CancellationToken cancellationToken) =>
            {
                await service.RemoveAddressAsync(id, version, cancellationToken);
                return Results.NoContent();
            }
        );

        me.MapGet(
            "/data-requests",
            (int? page, int? size, AccountService service, CancellationToken cancellationToken) => service.RequestsAsync(Pagination(page, size), cancellationToken)
        );

        me.MapPost(
            "/data-requests",
            (DataRequestInput request, AccountService service, CancellationToken cancellationToken) => service.RequestAsync(request.Kind, request.Note, cancellationToken)
        );

        me.MapGet(
            "/favorites",
            (int? page, int? size, AccountService service, CancellationToken cancellationToken) => service.FavoritesAsync(Pagination(page, size), cancellationToken)
        );

        me.MapPost(
            "/favorites",
            (FavoriteRequest request, AccountService service, CancellationToken cancellationToken) => service.FavoriteAsync(request.Kind, request.TargetId, cancellationToken)
        );

        me.MapDelete(
            "/favorites/{id:guid}",
            async (Guid id, AccountService service, CancellationToken cancellationToken) =>
            {
                await service.RemoveFavoriteAsync(id, cancellationToken);
                return Results.NoContent();
            }
        );

        me.MapGet(
            "/notifications",
            (int? page, int? size, AccountService service, CancellationToken cancellationToken) => service.NotificationsAsync(Pagination(page, size), cancellationToken)
        );

        me.MapPost(
            "/notifications/{id:guid}/read",
            async (Guid id, AccountService service, CancellationToken cancellationToken) =>
            {
                await service.ReadNotificationAsync(id, cancellationToken);
                return Results.NoContent();
            }
        );

        me.MapGet(
            "/encounters",
            (int? page, int? size, CareService service, CancellationToken cancellationToken) => service.EncountersAsync(true, Pagination(page, size), cancellationToken)
        );

        me.MapGet(
            "/encounters/{id:guid}",
            (Guid id, CareService service, CancellationToken cancellationToken) => service.RecordsAsync(id, true, cancellationToken)
        );
    }
}
