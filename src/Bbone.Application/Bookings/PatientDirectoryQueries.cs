using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record PatientSummary(Guid Id, string Name, string Phone, DateOnly? DateOfBirth);
/// <summary>The directory exposes contact data for the actor's assigned clinics, not clinical records.</summary>
public sealed class PatientDirectoryQueries(IBboneDb database, IActor actor)
{
    public async Task<Paged<PatientSummary>> ListAsync(string? search, PageRequest pagination, CancellationToken cancellationToken)
    {
        var assignedClinics = database.ClinicGrants.Where(grant => grant.UserId == actor.UserId).Select(grant => grant.ClinicId);
        var appointments = database.Appointments.Where(appointment => actor.Role == Roles.Admin || assignedClinics.Contains(appointment.ClinicId));
        if (actor.Is(Roles.Doctor))
        {
            appointments = appointments.Where(appointment => appointment.DoctorId == actor.UserId);
        }

        var patientIds = appointments.Select(appointment => appointment.UserId);
        var patients = database.Users.AsNoTracking().Where(user => patientIds.Contains(user.Id));
        if (search is not null)
        {
            var term = search.Trim().ToLower();
            patients = patients.Where(patient => patient.Name.ToLower().Contains(term) || patient.Phone.Contains(term));
        }

        var result = await patients.OrderBy(patient => patient.Name).ThenBy(patient => patient.Id).Select(patient => new PatientSummary(patient.Id, patient.Name, patient.Phone, patient.DateOfBirth))
            .PageAsync(pagination, cancellationToken);
        database.AuditEvents.Add(new AuditEvent
            {
                ActorId = actor.UserId,
                Action = "PatientDirectoryRead",
                EntityType = "User",
                CorrelationId = actor.CorrelationId
            });
        await database.SaveChangesAsync(cancellationToken);
        return result;
    }
}
