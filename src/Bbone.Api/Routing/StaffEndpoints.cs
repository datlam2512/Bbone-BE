using Bbone.Application;
using Bbone.Domain;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class StaffEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var staff = api.MapGroup("/staff").WithTags("Clinic staff").RequireAuthorization(ApiPolicies.ClinicStaff);

        staff.MapGet(
            "/appointments",
            (
                Guid? clinicId,
                AppointmentStatus? status,
                int? page,
                int? size,
                BookingService service,
                CancellationToken cancellationToken
            ) => service.ListAsync(true, clinicId, status, Pagination(page, size), cancellationToken)
        );

        staff.MapPost(
            "/appointments/{id:guid}/status",
            (Guid id, AppointmentTransition request, BookingService service, CancellationToken cancellationToken) => service.TransitionAsync(id, request.Status, new(request.Version, request.Reason), cancellationToken)
        );

        staff.MapGet("/slots", (Guid clinicId, DateTime from, DateTime to, int? page, int? size, BookingService service, CancellationToken cancellationToken) =>
            service.StaffSlotsAsync(clinicId, from, to, Pagination(page, size), cancellationToken)).RequireAuthorization(ApiPolicies.ClinicManager);
        staff.MapGet("/clinics/{clinicId:guid}/doctors", (Guid clinicId, BookingService service, CancellationToken cancellationToken) =>
            service.DoctorsAsync(clinicId, cancellationToken)).RequireAuthorization(ApiPolicies.ClinicManager);

        staff.MapPost(
            "/slots",
            (SlotInput request, BookingService service, CancellationToken cancellationToken) => service.CreateSlotAsync(request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ClinicManager);

        staff.MapPut(
            "/slots/{id:guid}",
            (Guid id, SlotUpdate request, BookingService service, CancellationToken cancellationToken) => service.UpdateSlotAsync(id, request.Capacity, request.Active, request.Version, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.ClinicManager);

        staff.MapGet(
            "/patients",
            (string? search, int? page, int? size, PatientDirectoryQueries queries, CancellationToken cancellationToken) => queries.ListAsync(search, Pagination(page, size), cancellationToken)
        );

        staff.MapGet(
            "/encounters",
            (int? page, int? size, CareService service, CancellationToken cancellationToken) => service.EncountersAsync(false, Pagination(page, size), cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Doctor);

        staff.MapGet(
            "/encounters/{id:guid}",
            (Guid id, CareService service, CancellationToken cancellationToken) => service.RecordsAsync(id, false, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Doctor);

        staff.MapPost(
            "/encounters/{id:guid}/records",
            (Guid id, ClinicalInput request, CareService service, CancellationToken cancellationToken) => service.DraftAsync(id, request, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Doctor);

        staff.MapPost(
            "/records/{id:guid}/sign",
            (Guid id, PublishRequest request, CareService service, CancellationToken cancellationToken) => service.SignAsync(id, request.Version, request.Published, cancellationToken)
        )
            .RequireAuthorization(ApiPolicies.Doctor);
    }
}
