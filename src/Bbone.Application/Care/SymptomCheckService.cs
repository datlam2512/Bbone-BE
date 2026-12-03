using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record SymptomQuestion(string Id, string Label, string[] Options, string SourceUrl, string Trigger = "");
public sealed record SymptomDefinition(string Region, string Label, string Revision, SymptomQuestion[] Questions, string Disclaimer);
public sealed record SymptomCheckInput(string Region, string Revision, Dictionary<string, string> Answers, bool Consent);
public sealed record SaveSymptomCheckInput(string ClaimToken, bool Consent);
public sealed record SymptomCheckSnapshot(Guid Id, string Region, string Revision, Dictionary<string, string> Answers,
    string Outcome, string Advice, string[] Reasons, string[] Sources, DateTime ExpiresAt);

/// <summary>Maps self-reported warning signs to published care-seeking guidance. No diagnosis or risk score.</summary>
public sealed class SymptomCheckService(IBboneDb database, IActor actor, ISecretCipher cipher,
    ApplicationOperations operations, TimeProvider clock)
{
    public const string Revision = "nhs-guidance-2026-11-v2";
    const string Joint = "https://www.nhs.uk/symptoms/joint-pain/";
    const string Back = "https://www.nhs.uk/conditions/back-pain/";
    const string Disclaimer = "Công cụ dành cho người từ 18 tuổi, hỗ trợ ghi nhận triệu chứng và tra cứu hướng dẫn đi khám từ NHS. Không phải thang điểm y khoa đã được thẩm định, không chẩn đoán bệnh và không thay thế khám trực tiếp.";
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static readonly string[] YesNo = ["Có", "Không", "Không chắc"];
    static readonly Dictionary<string, (string Label, string Source)> Regions = new()
    {
        ["shoulder"] = ("Cổ – Vai – Gáy", "https://www.nhs.uk/symptoms/shoulder-pain/"),
        ["spine"] = ("Cột sống / Lưng", Back),
        ["elbow"] = ("Tay – Khuỷu tay", "https://www.nhs.uk/symptoms/elbow-and-arm-pain/"),
        ["wrist"] = ("Bàn tay – Cổ tay", "https://www.nhs.uk/symptoms/hand-pain/wrist-pain/"),
        ["knee"] = ("Đầu gối", "https://www.nhs.uk/symptoms/knee-pain/"),
        ["hip"] = ("Hông", "https://www.nhs.uk/symptoms/hip-pain/"),
        ["ankle"] = ("Cổ chân – Bàn chân", "https://www.nhs.uk/symptoms/foot-pain/ankle-pain/")
    };

    public static SymptomDefinition Definition(string region)
    {
        region = Guard.Text(region, "Vùng cơ thể", 80);
        Guard.Against(!Regions.ContainsKey(region), "INVALID_REGION", "Vùng cơ thể không hợp lệ.");
        var (label, source) = Regions[region];
        var questions = new List<SymptomQuestion>
        {
            new("adult", "Bạn đã đủ 18 tuổi chưa?", ["Có", "Không"], ""),
            new("duration", "Triệu chứng đã xuất hiện bao lâu?", ["Mới xuất hiện", "Dưới 2 tuần", "Từ 2 tuần trở lên", "Tái diễn nhiều lần"], ""),
            new("impact", "Triệu chứng ảnh hưởng sinh hoạt hoặc giấc ngủ của bạn không?", YesNo, Joint, "Appointment"),
            new("injury", "Bạn có đau rất nhiều sau té ngã/chấn thương, hoặc vùng khớp bị lệch hình dạng không?", YesNo, Joint, "Emergency"),
            new("hot", "Vùng khớp có sưng và nóng, hoặc bạn đau khớp kèm sốt/rét run, cảm thấy không khoẻ không?", YesNo, Joint, "Urgent")
        };
        if (region is "knee" or "hip" or "ankle")
            questions.Add(new("weight", "Chân đang đau có khiến bạn không thể đi lại hoặc đứng chịu lực không?", YesNo, Joint, "Emergency"));
        if (region == "spine")
        {
            questions.Add(new("neurology", "Đau lưng có kèm tê/yếu cả hai chân, mất cảm giác vùng sinh dục/hậu môn hoặc mới rối loạn tiểu/đại tiện không?", YesNo, Back, "Emergency"));
            questions.Add(new("chest", "Đau lưng có kèm đau ngực hoặc bắt đầu sau tai nạn nghiêm trọng không?", YesNo, Back, "Emergency"));
            questions.Add(new("rapid", "Đau lưng có đột ngột rất dữ dội hoặc tăng nhanh không?", YesNo, Back, "Urgent"));
            questions.Add(new("night", "Bạn có sụt cân không chủ ý, đau tăng về đêm hoặc không đỡ khi nghỉ không?", YesNo, Back, "Appointment"));
        }
        if (region == "knee")
            questions.Add(new("locking", "Đầu gối có bị khoá khớp, khuỵu hoặc phát tiếng kêu kèm đau không?", YesNo, source, "Urgent"));
        if (region == "shoulder")
            questions.Add(new("arm", "Bạn có đau vai đột ngột rất dữ dội hoặc không thể cử động cánh tay không?", YesNo, source, "Urgent"));
        questions.Add(new("worsening", "Tình trạng đang tăng dần hoặc liên tục tái phát không?", YesNo, region == "spine" ? Back : Joint, "Appointment"));
        return new(region, label, Revision, questions.ToArray(), Disclaimer);
    }

    public static SymptomCheckSnapshot Evaluate(SymptomCheckInput request, DateTime now)
    {
        Guard.Against(!request.Consent, "CONSENT_REQUIRED", "Cần đồng ý xử lý câu trả lời.", 403);
        Guard.Against(request.Revision != Revision, "DEFINITION_CHANGED", "Bộ câu hỏi đã cập nhật. Vui lòng tải lại.", 409);
        var definition = Definition(request.Region);
        Guard.Against(request.Answers == null, "INCOMPLETE_ANSWERS", "Thiếu câu trả lời.");
        var answers = ScreeningEngine.Normalize(definition.Questions.Select(q => new ScreeningQuestion(q.Id, q.Label, q.Options)).ToArray(), request.Answers!);
        var matched = definition.Questions.Where(q => q.Trigger != "" && answers[q.Id] == "Có").ToArray();
        var outcome = matched.Any(q => q.Trigger == "Emergency") ? "Emergency" :
            matched.Any(q => q.Trigger == "Urgent") ? "Urgent" :
            answers["adult"] == "Không" || answers.Values.Contains("Không chắc") || matched.Length > 0 ||
            answers["duration"] is "Từ 2 tuần trở lên" or "Tái diễn nhiều lần" ? "Appointment" : "Information";
        var advice = outcome switch
        {
            "Emergency" => "Có dấu hiệu cần được đánh giá tại cơ sở cấp cứu ngay. Không chờ đặt lịch thông thường hoặc hoàn thành thêm bảng hỏi.",
            "Urgent" => "Bạn nên liên hệ cơ sở y tế để được đánh giá khẩn trong ngày. Nếu tình trạng nặng hoặc diễn tiến nhanh, đến cấp cứu.",
            "Appointment" => "Nên trao đổi trực tiếp với bác sĩ để đánh giá triệu chứng. Người dưới 18 tuổi cần người chăm sóc hỗ trợ và khám phù hợp lứa tuổi.",
            _ => "Chưa ghi nhận câu trả lời khớp các dấu hiệu cảnh báo trong bảng hỏi. Điều này không loại trừ bệnh. Nếu triệu chứng kéo dài, tăng lên hoặc khiến bạn lo lắng, hãy đi khám."
        };
        return new(Guid.NewGuid(), request.Region, Revision, answers, outcome, advice,
            matched.Select(q => q.Label).ToArray(), definition.Questions.Select(q => q.SourceUrl).Where(x => x != "").Distinct().ToArray(), now.AddHours(1));
    }

    public object Assess(SymptomCheckInput request)
    {
        var result = Evaluate(request, clock.GetUtcNow().UtcDateTime);
        return new { result.Id, result.Region, result.Revision, result.Outcome, result.Advice, result.Reasons, result.Sources,
            guidance = SymptomResultGuidance.From(result, Definition(result.Region)),
            result.ExpiresAt, disclaimer = Disclaimer, claimToken = cipher.Protect("symptom-check:v1:" + JsonSerializer.Serialize(result, Json)) };
    }

    public Task<SymptomCheckRecord> SaveAsync(SaveSymptomCheckInput request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("save-symptom-check", key, request, async () =>
        {
            Guard.Against(!request.Consent, "CONSENT_REQUIRED", "Cần đồng ý lưu kết quả vào hồ sơ.", 403);
            var snapshot = ReadClaim(cipher, request.ClaimToken);
            Guard.Against(snapshot == null || snapshot.ExpiresAt <= clock.GetUtcNow().UtcDateTime, "CLAIM_EXPIRED", "Kết quả đã hết hạn lưu. Vui lòng kiểm tra lại.", 410);
            var previous = await database.SymptomCheckRecords.FindAsync([snapshot!.Id], cancellationToken);
            if (previous != null)
            {
                Guard.Against(previous.UserId != actor.UserId, "INVALID_CLAIM", "Kết quả đã được lưu.", 409);
                return previous;
            }
            var record = new SymptomCheckRecord { Id = snapshot.Id, UserId = actor.UserId, Region = snapshot.Region,
                Revision = snapshot.Revision, AnswersJson = JsonSerializer.Serialize(snapshot.Answers, Json), Outcome = snapshot.Outcome, Advice = snapshot.Advice };
            database.SymptomCheckRecords.Add(record);
            database.Consents.Add(new Consent { UserId = actor.UserId, Purpose = "SymptomCheck", Granted = true, PolicyVersion = Revision });
            operations.RecordAudit("SymptomCheckSaved", record);
            return record;
        }, cancellationToken);

    /// <summary>Decrypts an assessment claim. Throws INVALID_CLAIM for tampered or foreign tokens; expiry is the caller's rule.</summary>
    internal static SymptomCheckSnapshot? ReadClaim(ISecretCipher cipher, string claimToken)
    {
        Guard.Text(claimToken, "Mã lưu kết quả", 30000);
        try
        {
            var payload = cipher.Unprotect(claimToken);
            Guard.Against(!payload.StartsWith("symptom-check:v1:", StringComparison.Ordinal), "INVALID_CLAIM", "Mã không thuộc kết quả kiểm tra triệu chứng.");
            return JsonSerializer.Deserialize<SymptomCheckSnapshot>(payload[17..], Json);
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException or FormatException)
        { throw new BusinessException("INVALID_CLAIM", "Mã lưu kết quả không hợp lệ."); }
    }

    public Task<Paged<SymptomCheckRecord>> HistoryAsync(PageRequest page, CancellationToken cancellationToken) =>
        database.SymptomCheckRecords.AsNoTracking().Where(x => x.UserId == actor.UserId).OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).PageAsync(page, cancellationToken);
}
