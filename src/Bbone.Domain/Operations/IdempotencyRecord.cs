namespace Bbone.Domain;

public sealed class IdempotencyRecord : Entity
{
    public Guid UserId { get; set; }
    public string Scope { get; set; } = "";
    public string Key { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public string ResponseJson { get; set; } = "";
}
