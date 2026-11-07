using Bbone.Domain;

namespace Bbone.Application;

public static class RequestDates
{
    public static DateTime RequireUtc(DateTime value)
    {
        Guard.Against(value.Kind != DateTimeKind.Utc, "UTC_REQUIRED", "Thời điểm phải có múi giờ UTC (hậu tố Z).");
        return value;
    }
}
