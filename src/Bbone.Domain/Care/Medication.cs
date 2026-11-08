namespace Bbone.Domain;

public sealed class Medication : Entity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Strength { get; set; } = "";
    public string Unit { get; set; } = "";
    public bool Active { get; set; } = true;
}
