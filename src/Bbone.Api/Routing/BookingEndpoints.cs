using Bbone.Application;
using Bbone.Domain;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class BookingEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var b = api.MapGroup("/appointments").WithTags("Bookings").RequireAuthorization();

        b.MapDelete("/holds/{id:guid}", async (Guid id, BookingService service, CancellationToken cancellationToken) =>
        {
            await service.ReleaseHoldAsync(id, cancellationToken);
            return Results.NoContent();
        });
        b.MapGet("/{id:guid}/booking-context", (Guid id, BookingService service, CancellationToken cancellationToken) => service.BookingContextAsync(id, cancellationToken));

        b.MapPost(
            "/holds/{slotId:guid}",
            (Guid slotId, HttpContext httpContext, BookingService service, CancellationToken cancellationToken) => service.HoldAsync(slotId, IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());

        b.MapPost(
            "/",
            (
                ConfirmBooking request,
                HttpContext httpContext,
                BookingService service,
                CancellationToken cancellationToken
            ) => service.ConfirmAsync(request, IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());

        b.MapGet(
            "/",
            (
                AppointmentStatus? status,
                int? page,
                int? size,
                BookingService service,
                CancellationToken cancellationToken
            ) => service.ListAsync(false, null, status, Pagination(page, size), cancellationToken)
        );

        b.MapGet("/{id:guid}", (Guid id, BookingService service, CancellationToken cancellationToken) => service.GetAsync(id, cancellationToken));

        b.MapPost(
            "/{id:guid}/cancel",
            (
                Guid id,
                ReasonRequest request,
                HttpContext httpContext,
                BookingService service,
                CancellationToken cancellationToken
            ) => service.CancelAsync(id, new(request.Version, request.Reason), IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());

        b.MapPost(
            "/{id:guid}/reschedule",
            (
                Guid id,
                RescheduleRequest request,
                HttpContext httpContext,
                BookingService service,
                CancellationToken cancellationToken
            ) => service.RescheduleAsync(id, request.HoldId, new(request.Version, request.Reason), IdempotencyKey(httpContext), cancellationToken)
        )
            .WithMetadata(new RequiresIdempotencyKey());
    }
}
