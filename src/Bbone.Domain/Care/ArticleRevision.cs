namespace Bbone.Domain;

/// <summary>Published article remains available while its replacement is reviewed.</summary>
public sealed class ArticleRevision : Entity
{
    public Guid ArticleId { get; set; }
    public Guid AuthorId { get; set; }
    public Guid? ApprovedBy { get; set; }
    public string CoverImageUrl { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string ReferencesJson { get; set; } = "[]";
    public DateTime? PublishAt { get; set; }
    public string Status { get; set; } = "Draft";
    public Guid BaseVersion { get; set; }
}

