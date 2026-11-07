namespace Bbone.Application;

public sealed record SlotInput(Guid ServiceId, Guid DoctorId, DateTime StartsAt, int Capacity);
public sealed record ConfirmBooking(Guid HoldId, string PatientName, string Phone, string Note, long AcceptedPrice = 0);
public sealed record BookingChange(Guid Version, string Reason);
