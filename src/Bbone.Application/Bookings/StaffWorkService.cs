using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record StaffNoteInput(Guid Version, string Note, bool NotifyPatient);
public sealed class StaffWorkService(IBboneDb database, IActor actor, ApplicationOperations operations, TimeProvider clock)
{
    private async Task<Appointment> AccessAsync(Guid id, CancellationToken cancellationToken)
    {
        var appointment = Guard.Found(await database.Appointments.FindAsync([id], cancellationToken));
        await actor.RequireClinicAsync(appointment.ClinicId, cancellationToken);
        Guard.Against(actor.Is(Roles.Doctor) && appointment.DoctorId != actor.UserId, "NOT_FOUND", "Lịch chưa được phân công.", 404);
        return appointment;
    }

    public async Task<Appointment> NoteAsync(Guid id, StaffNoteInput request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var appointment = await AccessAsync(id, cancellationToken);
        Guard.Version(appointment, request.Version);
        var note = Guard.Text(request.Note, "Ghi chú vận hành", 1000);
        database.AppointmentEvents.Add(new AppointmentEvent { AppointmentId = id, ActorId = actor.UserId, Action = "StaffNote", Reason = note });
        appointment.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        operations.RecordAudit("AppointmentStaffNoteAdded", appointment);
        if (request.NotifyPatient) operations.NotifyUser(appointment.UserId, "Thông tin lịch khám đã được cập nhật; vui lòng liên hệ cơ sở", "/appointments/" + id);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return appointment;
    }

    public async Task<object> EventsAsync(Guid id, CancellationToken cancellationToken)
    {
        await AccessAsync(id, cancellationToken);
        return await database.AppointmentEvents.AsNoTracking().Where(x => x.AppointmentId == id).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    public async Task<object> OverviewAsync(Guid clinicId, DateOnly date, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(clinicId, cancellationToken);
        var clinic = Guard.Found(await database.Clinics.FindAsync([clinicId], cancellationToken));
        var zone = TimeZoneInfo.FindSystemTimeZoneById(clinic.TimeZone);
        var start = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), zone);
        var end = TimeZoneInfo.ConvertTimeToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue), zone);
        var query = database.Appointments.AsNoTracking().Where(x => x.ClinicId == clinicId && x.StartsAt >= start && x.StartsAt < end);
        if (actor.Is(Roles.Doctor)) query = query.Where(x => x.DoctorId == actor.UserId);
        var counts = await query.GroupBy(x => x.Status).Select(x => new { Status = x.Key, Count = x.Count() }).ToListAsync(cancellationToken);
        return new { clinicId, date, clinic.TimeZone, generatedAt = clock.GetUtcNow(), counts };
    }
}
