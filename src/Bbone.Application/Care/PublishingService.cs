using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record ContentReference(string Title, string Url);
public sealed record RevisionInput(Guid BaseVersion, string Title, string Content, ContentReference[] References, string? CoverImageUrl = null);
public sealed record RejectRevisionRequest(Guid Version, string Reason);
public sealed record ApproveRevisionRequest(Guid Version, DateTime? PublishAt);

public sealed class PublishingService(IBboneDb database, IActor actor, ApplicationOperations operations, TimeProvider clock)
{
    public Task<Paged<ArticleRevision>> ListAsync(string? status, PageRequest page, CancellationToken cancellationToken)
    {
        var query = database.ArticleRevisions.AsNoTracking();
        if (!actor.Is(Roles.Admin, Roles.Reviewer, Roles.Doctor)) query = query.Where(x => x.AuthorId == actor.UserId);
        if (status != null)
        {
            Guard.Against(status is not ("Draft" or "Approved" or "Published" or "Superseded" or "NeedsReview" or "Rejected"), "INVALID_STATUS", "Trạng thái bản sửa không hợp lệ.");
            query = query.Where(x => x.Status == status);
        }
        return query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).PageAsync(page, cancellationToken);
    }

    public async Task<object> DetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var revision = Guard.Found(await database.ArticleRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken));
        Guard.Against(revision.AuthorId != actor.UserId && !actor.Is(Roles.Admin, Roles.Reviewer, Roles.Doctor), "NOT_FOUND", "Không tìm thấy bản sửa.", 404);
        var article = Guard.Found(await database.Articles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == revision.ArticleId, cancellationToken));
        return new { revision, article.RequiresMedicalReview, article.Slug, currentArticleVersion = article.Version };
    }

    public async Task<ArticleRevision> RejectAsync(Guid id, RejectRevisionRequest request, CancellationToken cancellationToken)
    {
        var revision = Guard.Found(await database.ArticleRevisions.FindAsync([id], cancellationToken));
        Guard.Version(revision, request.Version);
        Guard.Against(revision.Status is not ("Draft" or "Approved"), "INVALID_TRANSITION", "Bản sửa không còn chờ duyệt/xuất bản.", 409);
        Guard.Against(revision.AuthorId == actor.UserId, "SEPARATION_OF_DUTIES", "Người soạn không tự xử lý duyệt.", 403);
        var article = Guard.Found(await database.Articles.FindAsync([revision.ArticleId], cancellationToken));
        Guard.Against(article.RequiresMedicalReview ? !actor.Is(Roles.Doctor) : !actor.Is(Roles.Doctor, Roles.Reviewer), "REVIEW_REQUIRED", "Cần người duyệt phù hợp.", 403);
        revision.Status = "Rejected";
        operations.RecordAudit("ArticleRevisionRejected", revision, Guard.Text(request.Reason, "Lý do từ chối", 1000));
        await database.SaveChangesAsync(cancellationToken);
        return revision;
    }

    public async Task<ArticleRevision> CreateAsync(Guid articleId, RevisionInput request, CancellationToken cancellationToken)
    {
        var article = Guard.Found(await database.Articles.FindAsync([articleId], cancellationToken));
        Guard.Version(article, request.BaseVersion);
        Guard.Against(article.AuthorId != actor.UserId && !actor.Is(Roles.Admin), "FORBIDDEN", "Chỉ tác giả hoặc quản trị tạo bản thay thế.", 403);
        Guard.Text(request.Content, "Nội dung", 100000);
        Guard.Against(request.References == null, "INVALID_REFERENCES", "Cần danh sách tài liệu tham khảo.");
        Guard.Against(request.Content.Contains('<') || request.Content.Contains('>'), "HTML_NOT_ALLOWED", "Chỉ nhận văn bản/Markdown.");
        Guard.Against(request.References!.Length > 50, "INVALID_REFERENCES", "Tối đa 50 tài liệu tham khảo.");
        foreach (var reference in request.References)
        {
            Guard.Text(reference.Title, "Tên tài liệu", 300);
            Guard.Against(!Uri.TryCreate(reference.Url, UriKind.Absolute, out var uri) || uri.Scheme != "https", "INVALID_REFERENCE", "Tham chiếu cần HTTPS.");
        }
        var revision = new ArticleRevision
        {
            ArticleId = article.Id, AuthorId = actor.UserId, BaseVersion = article.Version,
            CoverImageUrl = PublicMedia.ImageUrl(request.CoverImageUrl ?? article.CoverImageUrl),
            Title = Guard.Text(request.Title, "Tiêu đề", 300), Content = Guard.Text(request.Content, "Nội dung", 100000),
            ReferencesJson = JsonSerializer.Serialize(request.References)
        };
        database.ArticleRevisions.Add(revision);
        operations.RecordAudit("ArticleRevisionCreated", revision);
        await database.SaveChangesAsync(cancellationToken);
        return revision;
    }

    public async Task<ArticleRevision> ApproveAsync(Guid id, ApproveRevisionRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var revision = Guard.Found(await database.ArticleRevisions.FindAsync([id], cancellationToken));
        Guard.Version(revision, request.Version);
        Guard.Against(revision.Status != "Draft", "INVALID_TRANSITION", "Bản nháp đã được xử lý.", 409);
        var article = Guard.Found(await database.Articles.FindAsync([revision.ArticleId], cancellationToken));
        Guard.Version(article, revision.BaseVersion);
        Guard.Against(revision.AuthorId == actor.UserId, "SEPARATION_OF_DUTIES", "Người soạn không tự duyệt.", 403);
        Guard.Against(article.RequiresMedicalReview ? !actor.Is(Roles.Doctor) : !actor.Is(Roles.Doctor, Roles.Reviewer),
            "REVIEW_REQUIRED", "Cần người duyệt phù hợp.", 403);
        if (request.PublishAt.HasValue) RequestDates.RequireUtc(request.PublishAt.Value);
        revision.ApprovedBy = actor.UserId;
        revision.Status = "Approved";
        revision.PublishAt = request.PublishAt ?? clock.GetUtcNow().UtcDateTime;
        if (revision.PublishAt <= clock.GetUtcNow().UtcDateTime) await ApplyAsync(database, revision, cancellationToken);
        operations.RecordAudit("ArticleRevisionApproved", revision);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return revision;
    }

    public async Task<object> ReferencesAsync(string slug, CancellationToken cancellationToken)
    {
        var article = Guard.Found(await database.Articles.AsNoTracking().SingleOrDefaultAsync(x => x.Slug == slug && x.Published, cancellationToken));
        var revision = await database.ArticleRevisions.AsNoTracking().SingleOrDefaultAsync(x => x.ArticleId == article.Id && x.Status == "Published", cancellationToken);
        return new { article.Id, article.AuthorId, article.ApprovedBy, article.UpdatedAt,
            references = revision == null ? [] : JsonSerializer.Deserialize<ContentReference[]>(revision.ReferencesJson) };
    }

    public static async Task ApplyAsync(IBboneDb database, ArticleRevision revision, CancellationToken cancellationToken)
    {
        var article = Guard.Found(await database.Articles.FindAsync([revision.ArticleId], cancellationToken));
        if (article.Version != revision.BaseVersion) { revision.Status = "NeedsReview"; return; }
        foreach (var prior in await database.ArticleRevisions.Where(x => x.ArticleId == article.Id && x.Status == "Published").ToListAsync(cancellationToken))
            prior.Status = "Superseded";
        article.Title = revision.Title;
        article.CoverImageUrl = revision.CoverImageUrl;
        article.Content = revision.Content;
        article.ApprovedBy = revision.ApprovedBy;
        article.Published = true;
        revision.Status = "Published";
    }
}

