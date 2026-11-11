namespace Bbone.Domain;

public sealed class DirectoryClinic
{
    public string Slug { get; set; } = "";
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Area { get; set; } = "";
    public Guid? ManagedClinicId { get; set; }
    public string? Phone { get; set; }
    public string SourceUrl { get; set; } = "";
    public int DisplayOrder { get; set; }
}
