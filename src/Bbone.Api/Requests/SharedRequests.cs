namespace Bbone.Api;

public sealed record VersionRequest(Guid Version);
public sealed record ReasonRequest(Guid Version, string Reason);
public sealed record PublishRequest(Guid Version, bool Published);
