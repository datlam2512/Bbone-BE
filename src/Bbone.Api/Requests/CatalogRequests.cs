namespace Bbone.Api;

public sealed record CartRequest(Guid ProductId, int Quantity, Guid? Version);
public sealed record StockRequest(int Delta, string Reason, Guid Version);
public sealed record ReviewRequest(string Kind, Guid TargetId, Guid EligibilityId, int Rating, string Comment);
