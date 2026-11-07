namespace Bbone.Domain;

public sealed class Address : Entity
{
    public Guid UserId { get; set; }
    public string Recipient { get; set; } = "";
    public string Phone { get; set; } = "";
    public string FullAddress { get; set; } = "";
    public bool IsDefault { get; set; }
}
