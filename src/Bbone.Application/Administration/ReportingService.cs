using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record PeriodReport(DateTime From, DateTime To, Guid? ClinicId, int Booked, int Completed, int Cancelled, int NoShow,
    double? AverageWaitMinutes, long? Paid, long? Refunded, long? NetCollected, long? CompletedOrderValue);

public sealed class ReportingService(IBboneDb database, IActor actor)
{
    public async Task<PeriodReport> GetAsync(DateTime from, DateTime to, Guid? clinicId, CancellationToken cancellationToken, Guid? serviceId = null, Guid? doctorId = null)
    {
        RequestDates.RequireUtc(from);
        RequestDates.RequireUtc(to);
        Guard.Against(to <= from || to - from > TimeSpan.FromDays(366), "INVALID_RANGE", "Khoảng báo cáo tối đa 366 ngày.");
        Guard.Against(!actor.Is(Roles.Admin, Roles.Finance, Roles.ClinicManager), "FORBIDDEN", "Không có quyền báo cáo.", 403);
        if (clinicId.HasValue) await actor.RequireClinicAsync(clinicId.Value, cancellationToken);
        Guard.Against(actor.Is(Roles.ClinicManager) && !clinicId.HasValue, "CLINIC_REQUIRED", "Chọn cơ sở thuộc phạm vi.", 403);
        var query = database.Appointments.AsNoTracking().Where(x => x.StartsAt >= from && x.StartsAt < to);
        if (clinicId.HasValue) query = query.Where(x => x.ClinicId == clinicId);
        else if (actor.Is(Roles.Finance)) query = query.Where(x => false); // Finance does not receive clinical operational data.
        if (doctorId.HasValue) query = query.Where(x => x.DoctorId == doctorId);
        if (serviceId.HasValue)
        {
            var slots = database.Slots.Where(x => x.ServiceId == serviceId).Select(x => x.Id);
            query = query.Where(x => slots.Contains(x.SlotId));
        }
        var appointments = await query.Select(x => new { x.Id, x.Status }).ToListAsync(cancellationToken);
        var ids = appointments.Select(x => x.Id).ToArray();
        var events = await database.AppointmentEvents.AsNoTracking().Where(x => ids.Contains(x.AppointmentId) &&
            (x.Action == "CheckedIn" || x.Action == "InProgress")).Select(x => new { x.AppointmentId, x.Action, x.CreatedAt }).ToListAsync(cancellationToken);
        var waits = events.GroupBy(x => x.AppointmentId).Select(group =>
        {
            var start = group.Where(x => x.Action == "InProgress").OrderBy(x => x.CreatedAt).FirstOrDefault();
            var arrival = group.Where(x => x.Action == "CheckedIn").OrderBy(x => x.CreatedAt).FirstOrDefault();
            return start == null || arrival == null ? (double?)null : Math.Max(0, (start.CreatedAt - arrival.CreatedAt).TotalMinutes);
        }).Where(x => x != null).Select(x => x!.Value).ToArray();
        long? paid = null, refunded = null, completedOrderValue = null;
        // Commerce metrics are system-wide and never leaked through a clinic-scoped report.
        if (!clinicId.HasValue && !serviceId.HasValue && !doctorId.HasValue && actor.Is(Roles.Admin, Roles.Finance))
        {
            paid = await database.Payments.Where(x => x.PaidAt >= from && x.PaidAt < to)
                .SumAsync(x => (long?)x.Amount, cancellationToken) ?? 0;
            refunded = await database.Refunds.Where(x => x.Status == RefundStatus.Succeeded && x.SucceededAt >= from && x.SucceededAt < to)
                .SumAsync(x => (long?)x.Amount, cancellationToken) ?? 0;
            completedOrderValue = await database.Orders.Where(x => x.Status == OrderStatus.Completed && x.CompletedAt >= from && x.CompletedAt < to)
                .SumAsync(x => (long?)x.Total, cancellationToken) ?? 0;
        }
        return new(from, to, clinicId, appointments.Count, appointments.Count(x => x.Status == AppointmentStatus.Completed),
            appointments.Count(x => x.Status == AppointmentStatus.Cancelled), appointments.Count(x => x.Status == AppointmentStatus.NoShow),
            waits.Length == 0 ? null : waits.Average(), paid, refunded, paid - refunded, completedOrderValue);
    }

    public static string Csv(PeriodReport report)
    {
        return "from_utc,to_utc,clinic_id,booked,completed,cancelled,no_show,average_wait_minutes,paid_vnd,refunded_vnd,net_collected_vnd,completed_order_value_vnd\r\n" +
            FormattableString.Invariant($"{report.From:O},{report.To:O},{report.ClinicId},{report.Booked},{report.Completed},{report.Cancelled},{report.NoShow},{report.AverageWaitMinutes},{report.Paid},{report.Refunded},{report.NetCollected},{report.CompletedOrderValue}\r\n");
    }
}


