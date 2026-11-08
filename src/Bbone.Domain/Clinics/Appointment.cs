namespace Bbone.Domain;

public sealed class Appointment : Entity
{
    public DateTime? LastReminderStartsAt { get; set; }
    public string Code { get; set; } = "";
    public Guid UserId { get; set; }
    public Guid ClinicId { get; set; }
    public Guid SlotId { get; set; }
    public Guid DoctorId { get; set; }
    public string PatientName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Note { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public string ClinicAddress { get; set; } = "";
    public long Price { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Confirmed;
    public DateTime CancellationDeadline { get; set; }
    public string PolicyVersion { get; set; } = "booking-v1";
    public DateTime? CompletedAt { get; set; }
}

