using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class SchedulingEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var staff = api.MapGroup("/staff/work").RequireAuthorization(ApiPolicies.ClinicStaff).WithTags("Staff / Work");
        staff.MapGet("/overview", (Guid clinicId, DateOnly date, StaffWorkService service, CancellationToken cancellationToken) => service.OverviewAsync(clinicId, date, cancellationToken));
        staff.MapGet("/appointments/{id:guid}/events", (Guid id, StaffWorkService service, CancellationToken cancellationToken) => service.EventsAsync(id, cancellationToken));
        staff.MapPost("/appointments/{id:guid}/notes", (Guid id, StaffNoteInput request, StaffWorkService service, CancellationToken cancellationToken) => service.NoteAsync(id, request, cancellationToken));
        var manager = api.MapGroup("/staff/scheduling").WithTags("Staff / Scheduling").RequireAuthorization(ApiPolicies.ClinicManager);
        manager.MapGet("/clinics/{clinicId:guid}", (Guid clinicId, SchedulingService service, CancellationToken cancellationToken) =>
            service.ListAsync(clinicId, cancellationToken));
        manager.MapPost("/recurrences", (WorkingScheduleInput request, SchedulingService service, CancellationToken cancellationToken) =>
            service.SaveAsync(null, request, cancellationToken));
        manager.MapPut("/recurrences/{id:guid}", (Guid id, WorkingScheduleInput request, SchedulingService service, CancellationToken cancellationToken) =>
            service.SaveAsync(id, request, cancellationToken));
        manager.MapPost("/recurrences/{id:guid}/generate", (Guid id, GenerateScheduleRequest request, SchedulingService service, CancellationToken cancellationToken) =>
            service.GenerateAsync(id, request, cancellationToken));
        manager.MapGet("/closures/preview", (Guid clinicId, DateTime from, DateTime to, SchedulingService service, CancellationToken cancellationToken) =>
            service.PreviewClosureAsync(clinicId, from, to, cancellationToken));
        manager.MapPost("/closures", (ClosureInput request, HttpContext httpContext, SchedulingService service, CancellationToken cancellationToken) =>
            service.CloseAsync(request, IdempotencyKey(httpContext), cancellationToken)).WithMetadata(new RequiresIdempotencyKey());
        manager.MapPost("/appointments/{id:guid}/doctor", (Guid id, AssignDoctorRequest request, SchedulingService service, CancellationToken cancellationToken) =>
            service.AssignAsync(id, request, cancellationToken));
        api.MapPost("/staff/appointments/desk", (WalkInBookingRequest request, HttpContext httpContext, SchedulingService service, CancellationToken cancellationToken) =>
            service.BookAtDeskAsync(request, IdempotencyKey(httpContext), cancellationToken))
            .RequireAuthorization(ApiPolicies.ClinicStaff).WithTags("Staff / Scheduling").WithMetadata(new RequiresIdempotencyKey());
    }
}

