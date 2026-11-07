namespace Bbone.Api;

public sealed record RescheduleRequest(Guid HoldId, Guid Version, string Reason);
public sealed record AppointmentTransition(Bbone.Domain.AppointmentStatus Status, Guid Version, string Reason);
public sealed record SlotUpdate(int Capacity, bool Active, Guid Version);
