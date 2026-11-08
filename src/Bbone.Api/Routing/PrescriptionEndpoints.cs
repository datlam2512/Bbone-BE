using Bbone.Application;
using static Bbone.Api.Routing.EndpointSupport;

namespace Bbone.Api.Routing;

public static class PrescriptionEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var doctor = api.MapGroup("/staff/prescriptions").RequireAuthorization(ApiPolicies.Doctor).WithTags("Clinical / Prescriptions");
        doctor.MapGet("/medications", (string? search, int? page, int? size, PrescriptionService service, CancellationToken cancellationToken) =>
            service.MedicationsAsync(search, Pagination(page, size), cancellationToken));
        doctor.MapPost("/", (PrescriptionInput request, PrescriptionService service, CancellationToken cancellationToken) => service.CreateAsync(request, cancellationToken));
        doctor.MapPost("/{id:guid}/sign", (Guid id, PrescriptionSignInput request, HttpContext httpContext, PrescriptionService service, CancellationToken cancellationToken) =>
            service.SignAsync(id, request, IdempotencyKey(httpContext), cancellationToken)).WithMetadata(new RequiresIdempotencyKey());
        doctor.MapPost("/{id:guid}/revoke", (Guid id, PrescriptionRevocationInput request, PrescriptionService service, CancellationToken cancellationToken) =>
            service.RevokeAsync(id, request, cancellationToken));
        api.MapGet("/prescriptions/{id:guid}", (Guid id, PrescriptionService service, CancellationToken cancellationToken) =>
            service.GetAsync(id, cancellationToken)).RequireAuthorization().WithTags("Clinical / Prescriptions");
        var medications = api.MapGroup("/admin/medications").RequireAuthorization(ApiPolicies.Admin).WithTags("Admin / Medications");
        medications.MapPost("/", (MedicationInput request, PrescriptionService service, CancellationToken cancellationToken) =>
            service.SaveMedicationAsync(null, request, cancellationToken));
        medications.MapPut("/{id:guid}", (Guid id, MedicationInput request, PrescriptionService service, CancellationToken cancellationToken) =>
            service.SaveMedicationAsync(id, request, cancellationToken));
    }
}
