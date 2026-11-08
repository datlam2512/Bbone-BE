namespace Bbone.Domain;

/// <summary>Local wall-clock recurrence; generated slots are stored in UTC.</summary>
public sealed class WorkingSchedule : Entity
{
    public Guid ServiceId { get; set; }
    public Guid DoctorId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly From { get; set; }
    public TimeOnly To { get; set; }
    public string TimeZoneId { get; set; } = "Asia/Ho_Chi_Minh";
    public int Capacity { get; set; } = 1;
    public bool Active { get; set; } = true;
}
