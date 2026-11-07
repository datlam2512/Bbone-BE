namespace Bbone.Api;

public sealed record DeliveryResolution(Guid Version, bool Apply, string Reason);
public sealed record ReturnInspection(Guid Version, bool Restock, string Evidence);
