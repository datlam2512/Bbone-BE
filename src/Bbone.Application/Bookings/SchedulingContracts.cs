namespace Bbone.Application;

public sealed record WorkingScheduleInput(Guid ServiceId, Guid DoctorId, DayOfWeek Day, TimeOnly From, TimeOnly To,
    string TimeZoneId, int Capacity, bool Active, Guid? Version);
public sealed record GenerateScheduleRequest(DateOnly From, DateOnly To);
public sealed record ClosureInput(Guid ClinicId, DateTime StartsAt, DateTime EndsAt, string Reason, bool CancelAffected);
public sealed record WalkInBookingRequest(Guid PatientId, Guid SlotId, long AcceptedPrice, string PatientName, string Phone, string Note);
public sealed record AssignDoctorRequest(Guid DoctorId, Guid Version, string Reason);
