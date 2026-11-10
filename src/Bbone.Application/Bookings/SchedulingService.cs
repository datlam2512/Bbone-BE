using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Application;

/// <summary>Clinic-scoped scheduling. Recurrences use local time, all committed slots use UTC.</summary>
public sealed class SchedulingService(IBboneDb database, IActor actor, ApplicationOperations operations,
    BookingService booking, TimeProvider clock, BusinessPolicyService policies)
{
    public async Task<WorkingSchedule> SaveAsync(Guid? id, WorkingScheduleInput request, CancellationToken cancellationToken)
    {
        var service = Guard.Found(await database.ClinicServices.FindAsync([request.ServiceId], cancellationToken));
        await actor.RequireClinicAsync(service.ClinicId, cancellationToken);
        Guard.Against(!Enum.IsDefined(request.Day) || request.From >= request.To || request.Capacity is < 1 or > 100,
            "INVALID_SCHEDULE", "Giờ làm hoặc sức chứa không hợp lệ.");
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZoneId); }
        catch (TimeZoneNotFoundException) { throw new BusinessException("INVALID_TIMEZONE", "Múi giờ không hợp lệ."); }
        Guard.Against(!await database.ClinicGrants.AnyAsync(x => x.UserId == request.DoctorId && x.ClinicId == service.ClinicId, cancellationToken),
            "DOCTOR_SCOPE", "Bác sĩ chưa thuộc cơ sở.");
        Guard.Found(await database.Users.SingleOrDefaultAsync(x => x.Id == request.DoctorId && x.Active && x.Role == Roles.Doctor, cancellationToken));
        var schedule = id.HasValue ? Guard.Found(await database.WorkingSchedules.FindAsync([id.Value], cancellationToken)) : new WorkingSchedule();
        if (id.HasValue)
        {
            Guard.Version(schedule, request.Version ?? Guid.Empty);
            Guard.Against(schedule.ServiceId != request.ServiceId, "IMMUTABLE_SERVICE", "Không chuyển lịch sang dịch vụ khác.");
        }
        schedule.ServiceId = request.ServiceId;
        schedule.DoctorId = request.DoctorId;
        schedule.Day = request.Day;
        schedule.From = request.From;
        schedule.To = request.To;
        schedule.TimeZoneId = request.TimeZoneId;
        schedule.Capacity = request.Capacity;
        schedule.Active = request.Active;
        if (!id.HasValue) database.WorkingSchedules.Add(schedule);
        operations.RecordAudit("WorkingScheduleSaved", schedule);
        await database.SaveChangesAsync(cancellationToken);
        return schedule;
    }

    public async Task<object> ListAsync(Guid clinicId, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(clinicId, cancellationToken);
        var serviceIds = database.ClinicServices.Where(x => x.ClinicId == clinicId).Select(x => x.Id);
        return new
        {
            schedules = await database.WorkingSchedules.AsNoTracking().Where(x => serviceIds.Contains(x.ServiceId))
                .OrderBy(x => x.Day).ThenBy(x => x.From).ToListAsync(cancellationToken),
            closures = await database.ClinicClosures.AsNoTracking().Where(x => x.ClinicId == clinicId)
                .OrderBy(x => x.StartsAt).ToListAsync(cancellationToken)
        };
    }

    public async Task<object> GenerateAsync(Guid id, GenerateScheduleRequest request, CancellationToken cancellationToken)
    {
        Guard.Against(request.To < request.From || request.To.DayNumber - request.From.DayNumber > 90,
            "INVALID_RANGE", "Sinh lịch tối đa 90 ngày.");
        var schedule = Guard.Found(await database.WorkingSchedules.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Active, cancellationToken));
        var service = Guard.Found(await database.ClinicServices.FindAsync([schedule.ServiceId], cancellationToken));
        await actor.RequireClinicAsync(service.ClinicId, cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZoneId);
        var created = new List<Guid>();
        var skipped = 0;
        for (var date = request.From; date <= request.To; date = date.AddDays(1))
        {
            if (date.DayOfWeek != schedule.Day) continue;
            for (var local = date.ToDateTime(schedule.From); local.AddMinutes(service.DurationMinutes) <= date.ToDateTime(schedule.To);
                local = local.AddMinutes(service.DurationMinutes))
            {
                if (zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local)) { skipped++; continue; }
                var start = TimeZoneInfo.ConvertTimeToUtc(local, zone);
                var end = start.AddMinutes(service.DurationMinutes);
                if (start <= clock.GetUtcNow().UtcDateTime ||
                    await database.ClinicClosures.AnyAsync(x => x.ClinicId == service.ClinicId && x.StartsAt < end && x.EndsAt > start, cancellationToken) ||
                    await database.Slots.AnyAsync(x => x.DoctorId == schedule.DoctorId && x.Active && x.StartsAt < end && x.EndsAt > start, cancellationToken))
                { skipped++; continue; }
                var slot = await booking.CreateSlotAsync(new SlotInput(service.Id, schedule.DoctorId, start, schedule.Capacity), cancellationToken);
                created.Add(slot.Id);
            }
        }
        return new { created, skipped };
    }

    public async Task<object> PreviewClosureAsync(Guid clinicId, DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(clinicId, cancellationToken);
        RequestDates.RequireUtc(from); RequestDates.RequireUtc(to);
        Guard.Against(to <= from || to - from > TimeSpan.FromDays(366), "INVALID_RANGE", "Khoảng đóng ca không hợp lệ.");
        return await database.Appointments.AsNoTracking().Where(x => x.ClinicId == clinicId && x.StartsAt < to && x.EndsAt > from
            && x.Status != AppointmentStatus.Cancelled && x.Status != AppointmentStatus.Completed && x.Status != AppointmentStatus.NoShow)
            .OrderBy(x => x.StartsAt).Select(x => new {x.Id,x.Code,x.PatientName,x.StartsAt,x.Status}).ToListAsync(cancellationToken);
    }

    public Task<ClinicClosure> CloseAsync(ClosureInput request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("clinic-close", key, request, async () =>
        {
            await actor.RequireClinicAsync(request.ClinicId, cancellationToken);
            RequestDates.RequireUtc(request.StartsAt);
            RequestDates.RequireUtc(request.EndsAt);
            Guard.Against(request.EndsAt <= request.StartsAt || request.EndsAt - request.StartsAt > TimeSpan.FromDays(366),
                "INVALID_RANGE", "Khoảng đóng cơ sở không hợp lệ.");
            var reason = Guard.Text(request.Reason, "Lý do", 1000);
            var affected = await database.Appointments.Where(x => x.ClinicId == request.ClinicId &&
                x.StartsAt < request.EndsAt && x.EndsAt > request.StartsAt &&
                x.Status != AppointmentStatus.Cancelled && x.Status != AppointmentStatus.Completed && x.Status != AppointmentStatus.NoShow)
                .ToListAsync(cancellationToken);
            Guard.Against(affected.Any(x => x.Status != AppointmentStatus.Confirmed), "CARE_IN_PROGRESS", "Có bệnh nhân đang tiếp đón/khám.", 409);
            Guard.Against(affected.Count > 0 && !request.CancelAffected, "AFFECTED_APPOINTMENTS",
                "Có lịch bị ảnh hưởng; cần xác nhận hủy và thông báo.", 409);
            var slots = await database.Slots.Where(x => x.ClinicId == request.ClinicId && x.StartsAt < request.EndsAt && x.EndsAt > request.StartsAt)
                .ToListAsync(cancellationToken);
            var slotIds = slots.Select(x => x.Id).ToArray();
            var holds = await database.BookingHolds.Where(x => slotIds.Contains(x.SlotId) && !x.Released && !x.Converted).ToListAsync(cancellationToken);
            foreach (var hold in holds) { hold.Released = true; slots.Single(x => x.Id == hold.SlotId).Reserved--; }
            foreach (var appointment in affected)
            {
                appointment.Status = AppointmentStatus.Cancelled;
                slots.Single(x => x.Id == appointment.SlotId).Reserved--;
                database.AppointmentEvents.Add(new AppointmentEvent { AppointmentId = appointment.Id, ActorId = actor.UserId, Action = "Cancelled", Reason = reason });
                operations.NotifyUser(appointment.UserId, "Cơ sở đóng ca; lịch khám đã hủy. Vui lòng đặt lại.", "/appointments/" + appointment.Id);
                operations.RecordAudit("ClosureCancelledAppointment", appointment, reason);
            }
            foreach (var slot in slots) slot.Active = false;
            var closure = new ClinicClosure { ClinicId = request.ClinicId, StartsAt = request.StartsAt, EndsAt = request.EndsAt, Reason = reason };
            database.ClinicClosures.Add(closure);
            operations.RecordAudit("ClinicClosed", closure, reason);
            return closure;
        }, cancellationToken);

    public Task<Appointment> BookAtDeskAsync(WalkInBookingRequest request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("desk-booking", key, request, async () =>
        {
            var slot = Guard.Found(await database.Slots.FindAsync([request.SlotId], cancellationToken));
            await actor.RequireClinicAsync(slot.ClinicId, cancellationToken);
            var service = Guard.Found(await database.ClinicServices.FindAsync([slot.ServiceId], cancellationToken));
            var clinic = Guard.Found(await database.Clinics.FindAsync([slot.ClinicId], cancellationToken));
            var patient = Guard.Found(await database.Users.SingleOrDefaultAsync(x => x.Id == request.PatientId && x.Active && x.Verified, cancellationToken));
            Guard.Against(!slot.Active || !service.Active || !clinic.Active || slot.Reserved >= slot.Capacity || slot.StartsAt <= clock.GetUtcNow().UtcDateTime,
                "SLOT_UNAVAILABLE", "Slot không còn khả dụng.", 409);
            Guard.Against(await database.ClinicClosures.AnyAsync(x => x.ClinicId == slot.ClinicId && x.StartsAt < slot.EndsAt && x.EndsAt > slot.StartsAt, cancellationToken),
                "CLINIC_CLOSED", "Cơ sở đóng ca.", 409);
            Guard.Against(request.AcceptedPrice != service.Price, "PRICE_CHANGED", "Cần xác nhận giá mới.", 409);
            Guard.Against(await database.Appointments.AnyAsync(x => x.UserId == patient.Id && x.Status != AppointmentStatus.Cancelled &&
                x.Status != AppointmentStatus.NoShow && x.StartsAt < slot.EndsAt && x.EndsAt > slot.StartsAt, cancellationToken),
                "APPOINTMENT_OVERLAP", "Bệnh nhân có lịch trùng.", 409);
            patient.UpdatedAt = clock.GetUtcNow().UtcDateTime;
            slot.Reserved++;
            var appointment = new Appointment
            {
                PolicyVersion = (await policies.GetAsync(cancellationToken)).Version,
                Code = "BK-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
                UserId = patient.Id, SlotId = slot.Id, ClinicId = slot.ClinicId, DoctorId = slot.DoctorId,
                StartsAt = slot.StartsAt, EndsAt = slot.EndsAt,
                PatientName = Guard.Text(request.PatientName, "Tên bệnh nhân", 100), Phone = ContactValidation.Phone(request.Phone),
                Note = Guard.Text(request.Note, "Ghi chú", 1000, false), ServiceName = service.Name, ClinicAddress = clinic.Address,
                Price = service.Price, CancellationDeadline = slot.StartsAt.AddHours(-(await policies.GetAsync(cancellationToken)).CancellationCutoffHours)
            };
            database.Appointments.Add(appointment);
            database.AppointmentEvents.Add(new AppointmentEvent { AppointmentId = appointment.Id, ActorId = actor.UserId, Action = "DeskBooking", Reason = "Tạo tại quầy" });
            operations.RecordAudit("DeskBookingCreated", appointment);
            operations.NotifyUser(patient.Id, "Lịch khám tại quầy đã xác nhận", "/appointments/" + appointment.Id);
            return appointment;
        }, cancellationToken);

    public async Task<Appointment> AssignAsync(Guid id, AssignDoctorRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var appointment = Guard.Found(await database.Appointments.FindAsync([id], cancellationToken));
        await actor.RequireClinicAsync(appointment.ClinicId, cancellationToken);
        Guard.Version(appointment, request.Version);
        Guard.Against(appointment.Status is not (AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn), "INVALID_TRANSITION", "Đã bắt đầu hoặc kết thúc khám.", 409);
        var doctor = Guard.Found(await database.Users.SingleOrDefaultAsync(x => x.Id == request.DoctorId && x.Active && x.Role == Roles.Doctor, cancellationToken));
        Guard.Against(!await database.ClinicGrants.AnyAsync(x => x.UserId == doctor.Id && x.ClinicId == appointment.ClinicId, cancellationToken),
            "DOCTOR_SCOPE", "Bác sĩ chưa thuộc cơ sở.", 403);
        Guard.Against(await database.Appointments.AnyAsync(x => x.Id != id && x.DoctorId == doctor.Id &&
            x.Status != AppointmentStatus.Cancelled && x.Status != AppointmentStatus.NoShow && x.StartsAt < appointment.EndsAt && x.EndsAt > appointment.StartsAt, cancellationToken),
            "DOCTOR_BUSY", "Bác sĩ có lịch trùng.", 409);
        doctor.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        var slot = Guard.Found(await database.Slots.FindAsync([appointment.SlotId], cancellationToken));
        Guard.Against(slot.Reserved > 1, "SHARED_SLOT", "Slot có nhiều người; cần đổi lịch để phân công riêng.", 409);
        Guard.Against(await database.Slots.AnyAsync(x => x.Id != slot.Id && x.Active && x.DoctorId == doctor.Id && x.StartsAt < slot.EndsAt && x.EndsAt > slot.StartsAt, cancellationToken),
            "DOCTOR_BUSY", "Bác sĩ có slot làm việc trùng.", 409);
        slot.DoctorId = doctor.Id;
        appointment.DoctorId = doctor.Id;
        var encounter = await database.Encounters.SingleOrDefaultAsync(x => x.AppointmentId == id, cancellationToken);
        if (encounter != null)
        {
            Guard.Against(await database.ClinicalRecords.AnyAsync(x => x.EncounterId == encounter.Id, cancellationToken), "CLINICAL_RECORD_EXISTS", "Hồ sơ đã được ghi nhận.", 409);
            encounter.DoctorId = doctor.Id;
        }
        operations.RecordAudit("DoctorAssigned", appointment, Guard.Text(request.Reason, "Lý do", 1000));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return appointment;
    }
}




