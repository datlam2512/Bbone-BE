namespace Bbone.Domain;

public sealed class PublicImage : Entity
{
    public string Bucket { get; set; } = "";
    public string ObjectPath { get; set; } = "";
    public string Url { get; set; } = "";
    public string Kind { get; set; } = "";
    public string ContentType { get; set; } = "image/webp";
    public int Width { get; set; }
    public int Height { get; set; }
    public long Size { get; set; }
    public Guid UploadedBy { get; set; }
    public bool Archived { get; set; }
}