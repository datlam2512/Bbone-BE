namespace Bbone.Domain;

public sealed class Article : Entity
{
    public string CoverImageUrl { get; set; } = "";
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Category { get; set; } = "";
    public string Content { get; set; } = "";
    public Guid AuthorId { get; set; }
    public Guid? ApprovedBy { get; set; }
    public bool RequiresMedicalReview { get; set; } = true;
    public bool Published { get; set; }
}

