namespace Bbone.Api;

public sealed record CodRequest(Guid Version, string Evidence);
public sealed record RefundRequest(Guid PaymentId, long Amount, string Reason);
public sealed record RefundDecision(Guid Version, bool Approve, string Reason);
