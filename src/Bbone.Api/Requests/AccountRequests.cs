namespace Bbone.Api;

public sealed record ConsentRequest(string Purpose, string PolicyVersion, bool Granted);
public sealed record DataRequestInput(string Kind, string Note);
public sealed record FavoriteRequest(string Kind, Guid TargetId);
public sealed record DataDecision(Guid Version, string Status, string Note);
