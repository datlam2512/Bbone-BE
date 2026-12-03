using Bbone.Domain;
using static Bbone.Application.HealthAssistantSafety;

namespace Bbone.Application;

public sealed record HealthAssistantMessage(string Role, string Content);
public sealed record HealthAssistantInput(List<HealthAssistantMessage>? Messages, bool Consent, string? ClaimToken = null);

/// <param name="Source">"ai" when the model wrote the text, "safety" when a fixed safety reply was used.</param>
/// <param name="Action">CallEmergency, BookAppointment or null: what the UI should offer next.</param>
/// <param name="References">Knowledge excerpts the model was given; shown so users can read the original source.</param>
public sealed record HealthAssistantReply(string Reply, string Urgency, bool OutOfScope, string Source, string? Action, string Disclaimer,
    IReadOnlyList<HealthAssistantReference> References);

public sealed record HealthAssistantReference(string Title, string? Url, string Source);

/// <summary>
/// Chat about bone and joint symptoms on top of the NHS-based questionnaire. Conversations are not stored or logged.
/// The model only phrases a short overview; this service decides urgency, blocks unsafe output and always adds the disclaimer.
/// </summary>
public sealed class HealthAssistantService(IHealthAssistant assistant, IHealthKnowledge knowledge, ISecretCipher cipher, TimeProvider clock)
{
    public const int MaxMessages = 12;
    public const int MaxUserLength = 500;
    public const int MaxAssistantLength = 1000;

    public const string Disclaimer = "Thông tin chỉ mang tính tham khảo, có thể chưa chính xác và không thay thế chẩn đoán của bác sĩ. Hãy làm theo hướng dẫn của bác sĩ điều trị.";

    const string EmergencyReply = "Bạn có nhắc tới dấu hiệu có thể cần cấp cứu. Nếu điều này đang xảy ra, hãy gọi 115 hoặc đến cơ sở cấp cứu gần nhất ngay, đừng chờ trao đổi thêm ở đây. Nếu đó không phải tình trạng hiện tại của bạn, hãy mô tả lại rõ hơn.";
    const string SelfHarmReply = "Mình rất tiếc vì bạn đang cảm thấy như vậy. Nếu bạn có ý nghĩ làm hại bản thân, hãy gọi 115 hoặc đến cơ sở y tế gần nhất ngay, và báo cho người thân hoặc người bạn tin tưởng ở cạnh bạn. Bạn không phải đối mặt một mình.";
    const string OutOfScopeReply = "Mình chỉ hỗ trợ định hướng chung về triệu chứng xương khớp, cơ và cột sống. Bạn có thể mô tả vị trí đau, thời gian xuất hiện và mức ảnh hưởng đến sinh hoạt để mình gợi ý bước tiếp theo.";

    public bool Available => assistant.Available;

    public string DataNotice => assistant.DataNotice;

    public async Task<HealthAssistantReply> ReplyAsync(HealthAssistantInput request, CancellationToken cancellationToken)
    {
        Guard.Against(!request.Consent, "CONSENT_REQUIRED", "Cần đồng ý xử lý nội dung trò chuyện.", 403);
        var turns = Validate(request.Messages);
        var latest = turns[^1].Text;
        var userText = string.Join(" ", turns.Where(t => t.Role == "user").Select(t => t.Text));

        if (MentionsSelfHarm(latest))
            return Fixed(SelfHarmReply, Emergency);

        var context = ReadContext(request.ClaimToken);
        var floor = Max(Floor(userText), context?.Outcome ?? Information);
        if (Floor(latest) == Emergency)
            return Fixed(EmergencyReply, Emergency);

        Guard.Against(!assistant.Available, "ASSISTANT_NOT_CONFIGURED", "Trợ lý AI chưa được bật trên máy chủ.", 503);
        var hits = await knowledge.SearchAsync(RetrievalQuery(turns, context), cancellationToken);
        var draft = await assistant.ReplyAsync(new AssistantPrompt(HealthAssistantPrompt.Build(context, hits), turns), cancellationToken);

        var urgency = Max(floor, draft.Urgency);
        var reply = Tidy(draft.Reply);
        if (draft.OutOfScope)
            return new(OutOfScopeReply, urgency, true, "safety", ActionFor(urgency), Disclaimer, []);
        if (reply.Length < 10 || IsForbiddenOutput(reply))
            return new(SafeFallback(urgency), urgency, false, "safety", ActionFor(urgency), Disclaimer, []);
        var references = hits.Select(h => new HealthAssistantReference(h.Chunk.Title, h.Chunk.Url, h.Chunk.Source))
            .DistinctBy(r => r.Url ?? r.Title).ToList();
        return new(reply, urgency, false, "ai", ActionFor(urgency), Disclaimer, references);
    }

    /// <summary>
    /// Follow-ups like "còn leo cầu thang thì sao?" carry little meaning alone, so the previous user turn and the
    /// questionnaire region are added to the search text.
    /// </summary>
    static string RetrievalQuery(List<AssistantTurn> turns, HealthAssistantContext? context)
    {
        var users = turns.Where(t => t.Role == "user").Select(t => t.Text).TakeLast(2);
        return string.Join(". ", (context is null ? users : users.Prepend(context.RegionLabel)));
    }

    static List<AssistantTurn> Validate(List<HealthAssistantMessage>? messages)
    {
        Guard.Against(messages is null || messages.Count == 0, "VALIDATION", "Cần ít nhất một tin nhắn.");
        // Only the most recent turns are sent: keeps prompts small for a local model and bounds client-supplied history.
        var turns = messages!.TakeLast(MaxMessages).Select(m =>
        {
            var role = m.Role?.Trim().ToLowerInvariant();
            Guard.Against(role is not ("user" or "assistant"), "VALIDATION", "Vai trò tin nhắn không hợp lệ.");
            var text = Guard.Text(m.Content, "Nội dung tin nhắn", role == "user" ? MaxUserLength : MaxAssistantLength);
            return new AssistantTurn(role!, text);
        }).ToList();
        Guard.Against(turns[^1].Role != "user", "VALIDATION", "Tin nhắn cuối phải là của người dùng.");
        while (turns[0].Role != "user") turns.RemoveAt(0);
        return turns;
    }

    HealthAssistantContext? ReadContext(string? claimToken)
    {
        if (string.IsNullOrWhiteSpace(claimToken)) return null;
        var snapshot = SymptomCheckService.ReadClaim(cipher, claimToken);
        // An expired result is ignored rather than rejected: the chat still works, it just loses the questionnaire context.
        if (snapshot is null || snapshot.ExpiresAt <= clock.GetUtcNow().UtcDateTime) return null;
        return new(SymptomCheckService.Definition(snapshot.Region).Label, snapshot.Outcome, snapshot.Reasons);
    }

    static HealthAssistantReply Fixed(string reply, string urgency) =>
        new(reply, urgency, false, "safety", ActionFor(urgency), Disclaimer, []);

    static string? ActionFor(string urgency) => urgency switch
    {
        Emergency => "CallEmergency",
        Urgent or HealthAssistantSafety.Appointment => "BookAppointment",
        _ => null
    };

    static string SafeFallback(string urgency) => urgency switch
    {
        Emergency or Urgent => "Tình trạng bạn mô tả nên được nhân viên y tế đánh giá sớm. Hãy liên hệ cơ sở y tế trong ngày, hoặc gọi 115 nếu triệu chứng nặng lên nhanh.",
        HealthAssistantSafety.Appointment => "Triệu chứng như bạn mô tả nên được bác sĩ khám trực tiếp để tìm nguyên nhân. Bạn có thể đặt lịch khám và ghi lại thời điểm bắt đầu, vị trí đau, điều gì làm đau tăng hoặc giảm.",
        _ => "Mình chưa thể đưa ra nhận định cụ thể cho trường hợp này. Hãy theo dõi triệu chứng, nghỉ ngơi hợp lý và đi khám nếu đau kéo dài, tăng lên hoặc ảnh hưởng sinh hoạt."
    };
}

public sealed record HealthAssistantContext(string RegionLabel, string Outcome, string[] Reasons);
