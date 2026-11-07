using System.Globalization;
using System.Text;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api;

public static class ReportEndpoints
{
    static string Csv(string value)
    {
        value = value.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        if (value.Length > 0 && "=+-@".Contains(value.TrimStart().FirstOrDefault()))
        {
            value = "'" + value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    public static void MapReports(this WebApplication app)
    {
        app.MapGet(
            "/api/v1/admin/reports/appointments.csv",
            async (
                Guid clinicId,
                DateTime from,
                DateTime to,
                IBboneDb database,
                IActor actor,
                CancellationToken cancellationToken
            ) =>
            {
                await actor.RequireClinicAsync(clinicId, cancellationToken);
                Guard.Against(to <= from || to - from > TimeSpan.FromDays(93), "INVALID_RANGE", "Xuất tối đa 93 ngày.");
                var rows = await database.Appointments.AsNoTracking().Where(appointment => appointment.ClinicId == clinicId && appointment.CreatedAt >= from && appointment.CreatedAt < to)
                    .OrderBy(appointment => appointment.CreatedAt)
                    .Take(10001)
                    .Select(appointment => new
                        {
                            appointment.Code,
                            appointment.ServiceName,
                            appointment.StartsAt,
                            appointment.Status,
                            appointment.Price
                        })
                    .ToListAsync(cancellationToken);
                Guard.Against(rows.Count > 10000, "EXPORT_TOO_LARGE", "Thu hẹp khoảng thời gian xuất dữ liệu.");
                var csv = new StringBuilder("Code,Service,StartsAtUtc,Status,PriceVND\r\n");
                foreach (var r in rows)
                {
                    csv.AppendLine(string.Join(
                        ",",
                        Csv(r.Code),
                        Csv(r.ServiceName),
                        Csv(r.StartsAt.ToString("O", CultureInfo.InvariantCulture)),
                        Csv(r.Status.ToString()),
                        r.Price.ToString(CultureInfo.InvariantCulture)
                    ));
                }

                database.AuditEvents.Add(new AuditEvent
                    {
                        ActorId = actor.UserId,
                        EntityId = clinicId,
                        EntityType = "Clinic",
                        Action = "AppointmentReportExport",
                        CorrelationId = actor.CorrelationId
                    });
                await database.SaveChangesAsync(cancellationToken);
                return Results.File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv; charset=utf-8", "appointments.csv");
            }
        )
            .WithTags("Reports")
            .RequireAuthorization(ApiPolicies.Reporting, ApiPolicies.Export);
    }
}
