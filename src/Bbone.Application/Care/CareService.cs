using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Application;

public sealed class CareService(
    IBboneDb database,
    IActor actor,
    ApplicationOperations operations,
    TimeProvider timeProvider,
    IOptions<BusinessOptions> options
)
{
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<Paged<Article>> ArticlesAsync(string? search, string? category, PageRequest pagination, CancellationToken cancellationToken)
    {
        var q = database.Articles.AsNoTracking().Where(article => article.Published);
        if (search != null)
        {
            var term = search.Trim().ToLower();
            q = q.Where(article => article.Title.ToLower().Contains(term));
        }

        if (category != null)
        {
            q = q.Where(article => article.Category == category);
        }

        return q.OrderByDescending(article => article.UpdatedAt).ThenBy(article => article.Id).PageAsync(pagination, cancellationToken);
    }

    public async Task<Article> ArticleAsync(string slug, CancellationToken cancellationToken) => Guard.Found(await database.Articles.AsNoTracking().SingleOrDefaultAsync(article => article.Slug == slug && article.Published, cancellationToken));

    public async Task<Article> SaveArticleAsync(Guid? id, ArticleInput request, CancellationToken cancellationToken)
    {
        var article = id.HasValue ? Guard.Found(await database.Articles.FindAsync([id.Value], cancellationToken)) : new Article
        {
            AuthorId = actor.UserId
        };
        Guard.Against(article.Published || article.ApprovedBy != null, "PUBLISHED_IMMUTABLE", "Tạo bản nháp mới thay vì sửa nội dung đang xuất bản.", 409);
        Guard.Against(article.AuthorId != actor.UserId && !actor.Is(Roles.Admin), "FORBIDDEN", "Chỉ tác giả hoặc quản trị sửa nháp.", 403);
        if (id.HasValue)
        {
            Guard.Version(article, request.Version ?? Guid.Empty);
        }

        article.CoverImageUrl = PublicMedia.ImageUrl(request.CoverImageUrl);
        article.Title = Guard.Text(request.Title, "Tiêu đề", 300);
        article.Slug = Guard.Text(request.Slug, "Slug", 200).ToLowerInvariant();
        Guard.Against(!System.Text.RegularExpressions.Regex.IsMatch(article.Slug, "^[a-z0-9]+(?:-[a-z0-9]+)*$"), "INVALID_SLUG", "Slug không hợp lệ.");
        article.Category = Guard.Text(request.Category, "Chuyên mục", 100);
        article.Content = Guard.Text(request.Content, "Nội dung", 100000);
        Guard.Against(
            article.Content.Contains('<') || article.Content.Contains('>'),
            "HTML_NOT_ALLOWED",
            "Nội dung chỉ nhận văn bản hoặc Markdown an toàn, không nhận HTML."
        );
        article.RequiresMedicalReview = request.RequiresMedicalReview;
        article.ApprovedBy = null;
        if (!id.HasValue)
        {
            database.Articles.Add(article);
        }

        operations.RecordAudit("ArticleDraftSaved", article);
        await database.SaveChangesAsync(cancellationToken);
        return article;
    }

    public async Task<Article> PublishArticleAsync(Guid id, Guid version, bool publish, CancellationToken cancellationToken)
    {
        var article = Guard.Found(await database.Articles.FindAsync([id], cancellationToken));
        Guard.Version(article, version);
        if (publish)
        {
            Guard.Against(article.AuthorId == actor.UserId, "SEPARATION_OF_DUTIES", "Người soạn không tự duyệt.", 403);
            Guard.Against(article.RequiresMedicalReview && !actor.Is(Roles.Doctor), "MEDICAL_REVIEW_REQUIRED", "Cần người duyệt chuyên môn.", 403);
            Guard.Against(!article.RequiresMedicalReview && !actor.Is(Roles.Reviewer, Roles.Doctor), "FORBIDDEN", "Cần quyền duyệt nội dung.", 403);
            article.ApprovedBy = actor.UserId;
        }

        article.Published = publish;
        operations.RecordAudit(publish ? "ArticlePublished" : "ArticleUnpublished", article);
        await database.SaveChangesAsync(cancellationToken);
        return article;
    }

    public async Task<ScreeningDefinition> CreateDefinitionAsync(ScreeningInput request, CancellationToken cancellationToken)
    {
        Guard.Against(
            request.Questions.Length == 0 || request.Questions.Length > 50 || request.Rules.Length == 0
            || request.Rules.Length > 100
            || request.TestCases.Length == 0,
            "INVALID_RULESET",
            "Cần câu hỏi, quy tắc và test case đã xác định."
        );
        Guard.Against(request.Questions.Select(x => x.Id).Distinct().Count() != request.Questions.Length, "DUPLICATE_QUESTION", "Mã câu hỏi trùng.");
        foreach (var q in request.Questions)
        {
            Guard.Text(q.Id, "Mã câu hỏi", 80);
            Guard.Text(q.Label, "Nội dung câu hỏi", 1000);
            Guard.Against(
                q.Options.Length == 0 || q.Options.Length > 20 || q.Options.Distinct().Count() != q.Options.Length,
                "INVALID_OPTIONS",
                "Lựa chọn không hợp lệ."
            );
        }

        foreach (var rule in request.Rules)
        {
            Guard.Text(rule.Level, "Mức tham khảo", 100);
            Guard.Text(rule.Advice, "Hướng dẫn", 10000);
            foreach (var match in rule.Matches)
            {
                Guard.Against(!request.Questions.Any(q => q.Id == match.Key && q.Options.Contains(match.Value)), "INVALID_RULE", "Điều kiện không thuộc bộ câu hỏi.");
            }
        }

        foreach (var t in request.TestCases)
        {
            ValidateAnswers(request.Questions, t.Answers);
            Guard.Against(Evaluate(request.Rules, t.Answers)?.Level != t.ExpectedLevel, "RULE_TEST_FAILED", "Test case chuyên môn không đạt.");
        }

        var d = new ScreeningDefinition
        {
            Region = Guard.Text(request.Region, "Vùng cơ thể", 80),
            Label = Guard.Text(request.Label, "Tên bộ câu hỏi"),
            Revision = request.Revision,
            QuestionsJson = JsonSerializer.Serialize(request.Questions, JsonOptions),
            RulesJson = JsonSerializer.Serialize(request.Rules, JsonOptions),
            Advice = Guard.Text(request.Advice, "Giới hạn sử dụng", 10000),
            AuthorId = actor.UserId
        };
        Guard.Against(request.Revision < 1, "INVALID_REVISION", "Phiên bản không hợp lệ.");
        database.ScreeningDefinitions.Add(d);
        operations.RecordAudit("ScreeningDraftCreated", d);
        await database.SaveChangesAsync(cancellationToken);
        return d;
    }

    static ScreeningRule? Evaluate(ScreeningRule[] rules, Dictionary<string, string> answers) => rules.FirstOrDefault(rule => rule.Matches.All(x => answers.TryGetValue(x.Key, out var value) && value == x.Value));

    static void ValidateAnswers(ScreeningQuestion[] questions, Dictionary<string, string> answers)
    {
        var normalized = ScreeningEngine.Normalize(questions, answers);
        answers.Clear();
        foreach (var answer in normalized) answers.Add(answer.Key, answer.Value);
    }
    public async Task<ScreeningDefinition> PublishDefinitionAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var d = Guard.Found(await database.ScreeningDefinitions.FindAsync([id], cancellationToken));
        Guard.Version(d, version);
        Guard.Against(d.AuthorId == actor.UserId || !actor.Is(Roles.Doctor), "MEDICAL_REVIEW_REQUIRED", "Cần bác sĩ khác người soạn phê duyệt.", 403);
        Guard.Against(d.Published, "PUBLISHED_IMMUTABLE", "Phiên bản đã xuất bản.", 409);
        foreach (var old in await database.ScreeningDefinitions.Where(x => x.Region == d.Region && x.Published).ToListAsync(cancellationToken))
        {
            old.Published = false;
        }

        await database.SaveChangesAsync(cancellationToken); // Release the unique active-region index inside the same transaction.
        d.Published = true;
        d.ApprovedBy = actor.UserId;
        operations.RecordAudit("ScreeningPublished", d);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return d;
    }

    public async Task<object> DefinitionAsync(string region, CancellationToken cancellationToken)
    {
        Guard.Against(!options.Value.ScreeningEnabled, "SCREENING_DISABLED", "Sàng lọc chưa được phê duyệt bật sử dụng.", 503);
        var d = Guard.Found(await database.ScreeningDefinitions.AsNoTracking().SingleOrDefaultAsync(x => x.Region == region && x.Published && x.ApprovedBy != null, cancellationToken));
        return new
        {
            d.Id,
            d.Region,
            d.Label,
            d.Revision,
            questions = JsonSerializer.Deserialize<ScreeningQuestion[]>(d.QuestionsJson, JsonOptions),
            disclaimer = d.Advice
        };
    }

    public Task<ScreeningResult> SubmitAsync(ScreeningSubmit request, string key, CancellationToken cancellationToken) => operations.ExecuteOnceAsync(
        "screening-submit",
        key,
        request,
        async () =>
        {
            Guard.Against(!options.Value.ScreeningEnabled, "SCREENING_DISABLED", "Sàng lọc chưa được bật.", 503);
            var consent = await database.Consents.Where(consent => consent.UserId == actor.UserId && consent.Purpose == "HealthScreening").OrderByDescending(consent => consent.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
            Guard.Against(consent is null || !consent.Granted, "CONSENT_REQUIRED", "Cần đồng ý xử lý dữ liệu sức khỏe.", 403);
            var d = Guard.Found(await database.ScreeningDefinitions.SingleOrDefaultAsync(x => x.Id == request.DefinitionId && x.Published && x.ApprovedBy != null, cancellationToken));
            var questions = JsonSerializer.Deserialize<ScreeningQuestion[]>(d.QuestionsJson, JsonOptions)!;
            ValidateAnswers(questions, request.Answers);
            var rule = Evaluate(JsonSerializer.Deserialize<ScreeningRule[]>(d.RulesJson, JsonOptions)!, request.Answers);
            Guard.Against(rule == null, "UNABLE_TO_ASSESS", "Không có quy tắc phù hợp. Vui lòng liên hệ cơ sở.", 422);
            var result = new ScreeningResult
            {
                UserId = actor.UserId,
                DefinitionId = d.Id,
                Region = d.Region,
                Revision = d.Revision,
                AnswersJson = JsonSerializer.Serialize(request.Answers, JsonOptions),
                Level = rule!.Level,
                AdviceSnapshot = rule.Advice + "\n" + d.Advice,
                SharedWithDoctor = request.SharedWithDoctor
            };
            database.ScreeningResults.Add(result);
            operations.RecordAudit("ScreeningSubmitted", result);
            return result;
        },
        cancellationToken
    );

    public Task<Paged<ScreeningResult>> HistoryAsync(PageRequest pagination, CancellationToken cancellationToken) => database.ScreeningResults.AsNoTracking().Where(x => x.UserId == actor.UserId).OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
        .PageAsync(pagination, cancellationToken);

    async Task<Encounter> ClinicalAccess(Guid encounterId, bool patient, CancellationToken cancellationToken)
    {
        var encounter = Guard.Found(await database.Encounters.FindAsync([encounterId], cancellationToken));
        if (patient)
        {
            Guard.Against(encounter.PatientId != actor.UserId, "NOT_FOUND", "Không tìm thấy hồ sơ.", 404);
        }
        else
        {
            Guard.Against(!actor.Is(Roles.Doctor) || encounter.DoctorId != actor.UserId, "FORBIDDEN", "Chỉ bác sĩ được phân công xem hồ sơ chuyên môn.", 403);
            await actor.RequireClinicAsync(encounter.ClinicId, cancellationToken);
        }

        operations.RecordAudit("ClinicalRecordRead", encounter);
        await database.SaveChangesAsync(cancellationToken);
        return encounter;
    }

    public async Task<object> RecordsAsync(Guid encounterId, bool patient, CancellationToken cancellationToken)
    {
        var e = await ClinicalAccess(encounterId, patient, cancellationToken);
        var records = await database.ClinicalRecords.AsNoTracking().Where(clinicalRecord => clinicalRecord.EncounterId == e.Id
            && (!patient || (clinicalRecord.SignedAt != null && clinicalRecord.PublishedToPatient)))
            .OrderBy(clinicalRecord => clinicalRecord.CreatedAt)
            .ToListAsync(cancellationToken);
        return new
        {
            encounter = e,
            records
        };
    }

    public async Task<ClinicalRecord> DraftAsync(Guid encounterId, ClinicalInput request, CancellationToken cancellationToken)
    {
        var encounter = await ClinicalAccess(encounterId, false, cancellationToken);
        Guard.Against(
            request.PrescriptionJson != "[]" && !options.Value.PrescriptionsEnabled,
            "PRESCRIPTIONS_DISABLED",
            "Kê đơn chưa được phê duyệt bật sử dụng.",
            503
        );
        using var parsed = JsonDocument.Parse(request.PrescriptionJson);
        Guard.Against(parsed.RootElement.ValueKind != JsonValueKind.Array, "INVALID_PRESCRIPTION", "Đơn thuốc phải là danh sách.");
        Guard.Against(parsed.RootElement.GetArrayLength() > 0, "STRUCTURED_PRESCRIPTION_REQUIRED", "Tạo đơn qua API kê đơn có danh mục và chữ ký.");
        if (request.AmendmentOf.HasValue)
        {
            var old = Guard.Found(await database.ClinicalRecords.FindAsync([request.AmendmentOf.Value], cancellationToken));
            Guard.Against(old.EncounterId != encounter.Id || old.SignedAt == null, "INVALID_AMENDMENT", "Chỉ bổ sung bản đã xác nhận của cùng lần khám.");
            Guard.Text(request.AmendmentReason, "Lý do bổ sung", 1000);
        }

        var clinicalRecord = new ClinicalRecord
        {
            EncounterId = encounter.Id,
            AuthorId = actor.UserId,
            Notes = Guard.Text(request.Notes, "Ghi nhận", 30000),
            Diagnosis = Guard.Text(request.Diagnosis, "Đánh giá", 10000, false),
            PrescriptionJson = request.PrescriptionJson,
            AmendmentOf = request.AmendmentOf,
            AmendmentReason = request.AmendmentReason
        };
        database.ClinicalRecords.Add(clinicalRecord);
        operations.RecordAudit("ClinicalDraftCreated", clinicalRecord);
        await database.SaveChangesAsync(cancellationToken);
        return clinicalRecord;
    }

    public async Task<ClinicalRecord> SignAsync(Guid id, Guid version, bool publish, CancellationToken cancellationToken)
    {
        var clinicalRecord = Guard.Found(await database.ClinicalRecords.FindAsync([id], cancellationToken));
        await ClinicalAccess(clinicalRecord.EncounterId, false, cancellationToken);
        Guard.Version(clinicalRecord, version);
        Guard.Against(clinicalRecord.SignedAt != null, "SIGNED_IMMUTABLE", "Bản đã chốt không sửa đè.", 409);
        clinicalRecord.SignedAt = timeProvider.GetUtcNow().UtcDateTime;
        clinicalRecord.PublishedToPatient = publish;
        operations.RecordAudit("ClinicalRecordSigned", clinicalRecord);
        await database.SaveChangesAsync(cancellationToken);
        return clinicalRecord;
    }

    public async Task<object> EncountersAsync(bool patient, PageRequest pagination, CancellationToken cancellationToken)
    {
        var q = database.Encounters.AsNoTracking();
        if (patient)
        {
            q = q.Where(encounter => encounter.PatientId == actor.UserId);
        }
        else
        {
            Guard.Against(!actor.Is(Roles.Doctor), "FORBIDDEN", "Cần quyền bác sĩ.", 403);
            var clinics = database.ClinicGrants.Where(x => x.UserId == actor.UserId).Select(x => x.ClinicId);
            q = q.Where(encounter => encounter.DoctorId == actor.UserId && clinics.Contains(encounter.ClinicId));
        }

        return await q.OrderByDescending(encounter => encounter.CreatedAt).ThenBy(encounter => encounter.Id).PageAsync(pagination, cancellationToken);
    }
}



