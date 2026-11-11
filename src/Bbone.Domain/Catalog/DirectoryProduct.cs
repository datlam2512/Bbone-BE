namespace Bbone.Domain;

public sealed class DirectoryProduct
{
    public string Slug { get; set; } = "";
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public string BodyArea { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public int DisplayOrder { get; set; }
    public List<DirectoryProductSize> Sizes { get; set; } = [];
}

public sealed class DirectoryProductSize
{
    public string ProductSlug { get; set; } = "";
    public string Size { get; set; } = "";
    public string Sku { get; set; } = "";
    public Guid? ManagedProductId { get; set; }
    public string SourceUrl { get; set; } = "";
    public int DisplayOrder { get; set; }
}
