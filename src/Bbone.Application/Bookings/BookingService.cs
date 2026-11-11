using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Application;

public sealed class BookingService(
    IBboneDb database,
    IActor actor,
    ApplicationOperations operations,
    TimeProvider timeProvider,
    BusinessPolicyService policies
)
{
    DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<object> AvailabilityAsync(Guid serviceId, DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        RequestDates.RequireUtc(from);
        RequestDates.RequireUtc(to);
        Guard.Against(to <= from || to - from > TimeSpan.FromDays(31), "INVALID_RANGE", "Khoảng ngày tối đa 31 ngày.");
        var service = Guard.Found(await database.ClinicServices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == serviceId && x.Active, cancellationToken));
        Guard.Found(await database.Clinics.AsNoTracking().SingleOrDefaultAsync(x => x.Id == service.ClinicId && x.Active, cancellationToken));
        // Vietnam has a fixed UTC+7 offset. Group in the displayed clinic timezone, not UTC dates.
        return await database.Slots.AsNoTracking().Where(x => x.ServiceId == serviceId && x.Active && x.StartsAt > Now
                && x.StartsAt >= from && x.StartsAt < to && x.Reserved < x.Capacity)
            .GroupBy(x => x.StartsAt.AddHours(7).Date)
            .Select(group => new { Date = group.Key, Available = group.Sum(x => x.Capacity - x.Reserved) })
            .OrderBy(x => x.Date).ToListAsync(cancellationToken);
    }

    public async Task<Paged<Slot>> StaffSlotsAsync(Guid clinicId, DateTime from, DateTime to, PageRequest page, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(clinicId, cancellationToken);
        RequestDates.RequireUtc(from);
        RequestDates.RequireUtc(to);
        Guard.Against(to <= from || to - from > TimeSpan.FromDays(31), "INVALID_RANGE", "Khoảng ngày tối đa 31 ngày.");
        return await database.Slots.AsNoTracking().Where(x => x.ClinicId == clinicId && x.StartsAt >= from && x.StartsAt < to)
            .OrderBy(x => x.StartsAt).ThenBy(x => x.Id).PageAsync(page, cancellationToken);
    }

    public async Task<object> DoctorsAsync(Guid clinicId, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(clinicId, cancellationToken);
        return await (from user in database.Users.AsNoTracking()
            join grant in database.ClinicGrants on user.Id equals grant.UserId
            where grant.ClinicId == clinicId && user.Active && user.Role == Roles.Doctor
            orderby user.Name select new { user.Id, user.Name }).ToListAsync(cancellationToken);
    }

    public async Task<object> BookingContextAsync(Guid id, CancellationToken cancellationToken)
    {
        var appointment = Guard.Found(await database.Appointments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor.UserId, cancellationToken));
        var slot = Guard.Found(await database.Slots.AsNoTracking().SingleOrDefaultAsync(x => x.Id == appointment.SlotId, cancellationToken));
        return new { appointment, slot.ServiceId };
    }

    public async Task ReleaseHoldAsync(Guid id, CancellationToken cancellationToken)
    {
        var hold = Guard.Found(await database.BookingHolds.SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor.UserId, cancellationToken));
        if (hold.Released || hold.Converted) return;
        var slot = Guard.Found(await database.Slots.FindAsync([hold.SlotId], cancellationToken));
        hold.Released = true;
        slot.Reserved--;
        operations.RecordAudit("BookingHoldReleased", hold);
        await database.SaveChangesAsync(cancellationToken);
    }

    public Task<Paged<Slot>> SlotsAsync(Guid service, DateTime from, DateTime to, PageRequest page, CancellationToken cancellationToken, bool includeFull = false)
    {
        RequestDates.RequireUtc(from);
        RequestDates.RequireUtc(to);
        Guard.Against(to <= from || to - from > TimeSpan.FromDays(31), "INVALID_RANGE", "Khoảng ngày tối đa 31 ngày.");
        return database.Slots.AsNoTracking().Where(slot => slot.ServiceId == service && slot.Active && slot.StartsAt > Now && slot.StartsAt >= from && slot.StartsAt < to
            && (includeFull || slot.Reserved < slot.Capacity))
            .OrderBy(slot => slot.StartsAt)
            .ThenBy(slot => slot.Id)
            .PageAsync(page, cancellationToken);
    }

    public async Task<Slot> CreateSlotAsync(SlotInput request, CancellationToken cancellationToken)
    {
        var service = Guard.Found(await database.ClinicServices.FindAsync([request.ServiceId], cancellationToken));
        await actor.RequireClinicAsync(service.ClinicId, cancellationToken);
        RequestDates.RequireUtc(request.StartsAt);
        Guard.Against(request.StartsAt <= Now || request.Capacity < 1 || request.Capacity > 100, "INVALID_SLOT", "Slot hoặc sức chứa không hợp lệ.");
        var doctor = await database.Users.SingleOrDefaultAsync(user => user.Id == request.DoctorId && user.Active && user.Role == Roles.Doctor, cancellationToken);
        Guard.Found(doctor);
        Guard.Against(
            !await database.ClinicGrants.AnyAsync(x => x.UserId == request.DoctorId && x.ClinicId == service.ClinicId, cancellationToken),
            "DOCTOR_SCOPE",
            "Bác sĩ chưa được phân công tại cơ sở."
        );
        var end = request.StartsAt.AddMinutes(service.DurationMinutes);
        Guard.Against(await database.ClinicClosures.AnyAsync(x => x.ClinicId == service.ClinicId && x.StartsAt < end && x.EndsAt > request.StartsAt, cancellationToken), "CLINIC_CLOSED", "Cơ sở đóng trong khung giờ này.", 409);
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        // Mutate doctor version to serialize overlapping schedule creation across instances.
        doctor!.UpdatedAt = Now;
        Guard.Against(
            await database.Slots.AnyAsync(slot => slot.DoctorId == request.DoctorId && slot.Active && slot.StartsAt < end && slot.EndsAt > request.StartsAt, cancellationToken),
            "SCHEDULE_CONFLICT",
            "Bác sĩ đã có slot trùng.",
            409
        );
        var slot = new Slot
        {
            ClinicId = service.ClinicId,
            ServiceId = request.ServiceId,
            DoctorId = request.DoctorId,
            StartsAt = request.StartsAt,
            EndsAt = end,
            Capacity = request.Capacity
        };
        database.Slots.Add(slot);
        operations.RecordAudit("SlotCreated", slot);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return slot;
    }

    public async Task<Slot> UpdateSlotAsync(Guid id, int capacity, bool active, Guid version, CancellationToken cancellationToken)
    {
        var slot = Guard.Found(await database.Slots.FindAsync([id], cancellationToken));
        await actor.RequireClinicAsync(slot.ClinicId, cancellationToken);
        Guard.Version(slot, version);
        Guard.Against(capacity < 1 || capacity > 100 || capacity < slot.Reserved, "CAPACITY_CONFLICT", "Sức chứa không được nhỏ hơn số chỗ đã giữ.", 409);
        Guard.Against(!active && slot.Reserved > 0, "AFFECTED_APPOINTMENTS", "Cần xử lý lịch ảnh hưởng trước khi đóng slot.", 409);
        slot.Capacity = capacity;
        slot.Active = active;
        operations.RecordAudit("SlotUpdated", slot);
        await database.SaveChangesAsync(cancellationToken);
        return slot;
    }

    async Task<Slot> AvailableSlot(Guid id, CancellationToken cancellationToken)
    {
        var slot = Guard.Found(await database.Slots.FindAsync([id], cancellationToken));
        var service = Guard.Found(await database.ClinicServices.FindAsync([slot.ServiceId], cancellationToken));
        var clinic = Guard.Found(await database.Clinics.FindAsync([slot.ClinicId], cancellationToken));
        Guard.Against(
            !slot.Active || !service.Active || !clinic.Active || slot.StartsAt <= Now || slot.Reserved >= slot.Capacity,
            "SLOT_UNAVAILABLE",
            "Slot không còn khả dụng.",
            409
        );
        return slot;
    }

    public Task<BookingHold> HoldAsync(Guid slotId, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "booking-hold",
        key,
        new { slotId },
        async () =>
        {
            var slot = await AvailableSlot(slotId, cancellationToken);
            Guard.Against(
                await database.Appointments.AnyAsync(
                    appointment => appointment.UserId == actor.UserId && appointment.Status != AppointmentStatus.Cancelled
                    && appointment.Status != AppointmentStatus.NoShow
                    && appointment.StartsAt < slot.EndsAt
                    && appointment.EndsAt > slot.StartsAt,
                    cancellationToken
                ),
                "APPOINTMENT_OVERLAP",
                "Bạn đã có lịch trùng thời gian.",
                409
            );
            slot.Reserved++;
            var hold = new BookingHold
            {
                UserId = actor.UserId,
                SlotId = slotId,
                ExpiresAt = Now.AddMinutes((await policies.GetAsync(cancellationToken)).HoldMinutes)
            };
            database.BookingHolds.Add(hold);
            return hold;
        },
        cancellationToken
    );

    public Task<Appointment> ConfirmAsync(ConfirmBooking request, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "booking-confirm",
        key,
        request,
        async () =>
        {
            var hold = Guard.Found(await database.BookingHolds.SingleOrDefaultAsync(hold => hold.Id == request.HoldId && hold.UserId == actor.UserId, cancellationToken));
            Guard.Against(hold.Released || hold.Converted || hold.ExpiresAt <= Now, "HOLD_EXPIRED", "Giữ chỗ không còn hiệu lực.", 409);
            var slot = Guard.Found(await database.Slots.FindAsync([hold.SlotId], cancellationToken));
            var service = Guard.Found(await database.ClinicServices.FindAsync([slot.ServiceId], cancellationToken));
            var clinic = Guard.Found(await database.Clinics.FindAsync([slot.ClinicId], cancellationToken));
            Guard.Against(!slot.Active || !service.Active || !clinic.Active || slot.StartsAt <= Now, "SLOT_UNAVAILABLE", "Slot không còn khả dụng.", 409);
            Guard.Against(request.AcceptedPrice != service.Price, "PRICE_CHANGED", "Giá dịch vụ đã thay đổi; cần xác nhận lại.", 409);
            var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
            user.UpdatedAt = Now;
            Guard.Against(
                await database.Appointments.AnyAsync(
                    appointment => appointment.UserId == actor.UserId && appointment.Status != AppointmentStatus.Cancelled
                    && appointment.Status != AppointmentStatus.NoShow
                    && appointment.StartsAt < slot.EndsAt
                    && appointment.EndsAt > slot.StartsAt,
                    cancellationToken
                ),
                "APPOINTMENT_OVERLAP",
                "Bạn đã có lịch trùng.",
                409
            );
            var a = new Appointment
            {
                PolicyVersion = (await policies.GetAsync(cancellationToken)).Version,
                Code = "BK-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
                UserId = actor.UserId,
                ClinicId = slot.ClinicId,
                SlotId = slot.Id,
                DoctorId = slot.DoctorId,
                StartsAt = slot.StartsAt,
                EndsAt = slot.EndsAt,
                PatientName = Guard.Text(request.PatientName, "Tên bệnh nhân", 100),
                Phone = ContactValidation.Phone(request.Phone),
                Note = Guard.Text(request.Note, "Ghi chú", 1000, false),
                ServiceName = service.Name,
                ClinicAddress = clinic.Address,
                Price = service.Price,
                CancellationDeadline = slot.StartsAt.AddHours(-(await policies.GetAsync(cancellationToken)).CancellationCutoffHours)
            };
            hold.Converted = true;
            database.Appointments.Add(a);
            Event(a, "Confirmed", "");
            operations.NotifyUser(a.UserId, "Lịch khám đã xác nhận", "/appointments/" + a.Id);
            return a;
        },
        cancellationToken
    );

    void Event(Appointment appointment, string action, string reason)
    {
        database.AppointmentEvents.Add(new AppointmentEvent
            {
                AppointmentId = appointment.Id,
                ActorId = actor.UserId,
                Action = action,
                Reason = reason
            });
        operations.RecordAudit("Appointment" + action, appointment, reason);
    }

    public async Task<Paged<Appointment>> ListAsync(
        bool staff,
        Guid? clinic,
        AppointmentStatus? status,
        PageRequest pagination,
        CancellationToken cancellationToken
    )
    {
        var q = database.Appointments.AsNoTracking();
        if (staff)
        {
            Guard.Against(!actor.Is(Roles.Admin, Roles.Receptionist, Roles.Doctor, Roles.ClinicManager), "FORBIDDEN", "Không có quyền.", 403);
            if (clinic.HasValue)
            {
                await actor.RequireClinicAsync(clinic.Value, cancellationToken);
                q = q.Where(appointment => appointment.ClinicId == clinic);
            }
            else if (!actor.Is(Roles.Admin))
            {
                var allowed = database.ClinicGrants.Where(x => x.UserId == actor.UserId).Select(x => x.ClinicId);
                q = q.Where(appointment => allowed.Contains(appointment.ClinicId));
            }

            if (actor.Is(Roles.Doctor))
            {
                q = q.Where(appointment => appointment.DoctorId == actor.UserId);
            }
        }
        else
        {
            q = q.Where(appointment => appointment.UserId == actor.UserId);
        }

        if (status.HasValue)
        {
            q = q.Where(appointment => appointment.Status == status);
        }

        return await q.OrderByDescending(appointment => appointment.StartsAt).ThenBy(appointment => appointment.Id).PageAsync(pagination, cancellationToken);
    }

    public async Task<Appointment> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var appointment = Guard.Found(await database.Appointments.AsNoTracking().SingleOrDefaultAsync(appointment => appointment.Id == id, cancellationToken));
        await Access(appointment, cancellationToken);
        return appointment;
    }

    async Task Access(Appointment appointment, CancellationToken cancellationToken)
    {
        if (appointment.UserId == actor.UserId)
        {
            return;
        }

        Guard.Against(!actor.Is(Roles.Admin, Roles.Receptionist, Roles.Doctor, Roles.ClinicManager), "NOT_FOUND", "Không tìm thấy dữ liệu.", 404);
        await actor.RequireClinicAsync(appointment.ClinicId, cancellationToken);
        if (actor.Is(Roles.Doctor))
        {
            Guard.Against(appointment.DoctorId != actor.UserId, "FORBIDDEN", "Lịch chưa được phân công.", 403);
        }
    }

    public Task<Appointment> CancelAsync(Guid id, BookingChange request, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "booking-cancel",
        key,
        new
        {
            id,
            // Persisted idempotency payload key; keep it stable for retries from older versions.
            r = request
        },
        async () =>
        {
            var appointment = Guard.Found(await database.Appointments.FindAsync([id], cancellationToken));
            await Access(appointment, cancellationToken);
            Guard.Version(appointment, request.Version);
            Guard.Against(!AppointmentRules.CanMove(appointment.Status, AppointmentStatus.Cancelled), "INVALID_TRANSITION", "Không thể hủy lịch này.", 409);
            if (appointment.UserId == actor.UserId)
            {
                Guard.Against(appointment.CancellationDeadline <= Now, "CANCELLATION_CUTOFF", "Đã quá hạn hủy; vui lòng liên hệ cơ sở.", 409);
            }

            appointment.Status = AppointmentStatus.Cancelled;
            var slot = Guard.Found(await database.Slots.FindAsync([appointment.SlotId], cancellationToken));
            slot.Reserved--;
            Event(appointment, "Cancelled", Guard.Text(request.Reason, "Lý do", 1000));
            operations.NotifyUser(appointment.UserId, "Lịch khám đã hủy", "/appointments/" + id);
            return appointment;
        },
        cancellationToken
    );

    public Task<Appointment> RescheduleAsync(Guid id, Guid holdId, BookingChange request, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "booking-reschedule",
        key,
        new
        {
            id,
            holdId,
            // Persisted idempotency payload key; keep it stable for retries from older versions.
            r = request
        },
        async () =>
        {
            var appointment = Guard.Found(await database.Appointments.FindAsync([id], cancellationToken));
            await Access(appointment, cancellationToken);
            Guard.Version(appointment, request.Version);
            Guard.Against(
                appointment.Status != AppointmentStatus.Confirmed || appointment.CancellationDeadline <= Now,
                "RESCHEDULE_UNAVAILABLE",
                "Không thể đổi lịch này.",
                409
            );
            var hold = Guard.Found(await database.BookingHolds.SingleOrDefaultAsync(hold => hold.Id == holdId && hold.UserId == actor.UserId, cancellationToken));
            Guard.Against(hold.Released || hold.Converted || hold.ExpiresAt <= Now, "HOLD_EXPIRED", "Giữ chỗ hết hạn.", 409);
            var next = Guard.Found(await database.Slots.FindAsync([hold.SlotId], cancellationToken));
            var old = Guard.Found(await database.Slots.FindAsync([appointment.SlotId], cancellationToken));
            Guard.Against(
                next.ClinicId != appointment.ClinicId || next.ServiceId != old.ServiceId || !next.Active
                || next.StartsAt <= Now,
                "INVALID_RESCHEDULE",
                "Chỉ đổi giờ cùng dịch vụ/cơ sở."
            );
            Guard.Against(
                await database.Appointments.AnyAsync(
                    x => x.Id != id && x.UserId == appointment.UserId && x.Status != AppointmentStatus.Cancelled
                    && x.Status != AppointmentStatus.NoShow
                    && x.StartsAt < next.EndsAt
                    && x.EndsAt > next.StartsAt,
                    cancellationToken
                ),
                "APPOINTMENT_OVERLAP",
                "Có lịch trùng.",
                409
            );
            old.Reserved--;
            hold.Converted = true;
            appointment.SlotId = next.Id;
            appointment.DoctorId = next.DoctorId;
            appointment.StartsAt = next.StartsAt;
            appointment.EndsAt = next.EndsAt;
            appointment.CancellationDeadline = next.StartsAt.AddHours(-(await policies.GetAsync(cancellationToken)).CancellationCutoffHours);
            Event(appointment, "Rescheduled", Guard.Text(request.Reason, "Lý do", 1000));
            operations.NotifyUser(appointment.UserId, "Lịch khám đã đổi", "/appointments/" + id);
            return appointment;
        },
        cancellationToken
    );

    public async Task<Appointment> TransitionAsync(Guid id, AppointmentStatus status, BookingChange request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var appointment = Guard.Found(await database.Appointments.FindAsync([id], cancellationToken));
        await actor.RequireClinicAsync(appointment.ClinicId, cancellationToken);
        Guard.Version(appointment, request.Version);
        Guard.Against(
            !AppointmentRules.CanMove(appointment.Status, status) || status == AppointmentStatus.Cancelled,
            "INVALID_TRANSITION",
            "Chuyển trạng thái không hợp lệ.",
            409
        );
        if (status is AppointmentStatus.InProgress or AppointmentStatus.Completed)
        {
            Guard.Against(!actor.Is(Roles.Doctor) || appointment.DoctorId != actor.UserId, "FORBIDDEN", "Chỉ bác sĩ được phân công thực hiện.", 403);
        }

        if (status == AppointmentStatus.NoShow)
        {
            Guard.Against(Now < appointment.EndsAt, "TOO_EARLY", "Chưa kết thúc giờ hẹn.");
        }

        if (status == AppointmentStatus.CheckedIn)
        {
            Guard.Against(Now < appointment.StartsAt.AddHours(-2) || Now > appointment.EndsAt.AddHours(4), "CHECKIN_WINDOW", "Ngoài cửa sổ tiếp đón.");
            if (!await database.Encounters.AnyAsync(encounter => encounter.AppointmentId == id, cancellationToken))
            {
                database.Encounters.Add(new Encounter
                    {
                        AppointmentId = id,
                        PatientId = appointment.UserId,
                        DoctorId = appointment.DoctorId,
                        ClinicId = appointment.ClinicId
                    });
            }
        }

        appointment.Status = status;
        if (status == AppointmentStatus.Completed)
        {
            appointment.CompletedAt = Now;
        }

        Event(appointment, status.ToString(), request.Reason);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return appointment;
    }
}



