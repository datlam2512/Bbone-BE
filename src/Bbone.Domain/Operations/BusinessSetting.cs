namespace Bbone.Domain;

public sealed class BusinessSetting : Entity
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public string Reason { get; set; } = "";
}
