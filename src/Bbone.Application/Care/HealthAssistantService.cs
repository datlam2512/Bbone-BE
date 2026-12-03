using System.Security.Cryptography;
using System.Text;
using Bbone.Domain;
using static Bbone.Application.HealthAssistantSafety;

namespace Bbone.Application;

/// <param name="Signature">Echo of the server's signature on an assistant reply; unsigned assistant turns are ignored.</param>
public sealed record HealthAssistantMessage(string Role, string Content, string? Signature = null);
public sealed record HealthAssistantInput(List<HealthAssistantMessage>? Messages, bool Consent, string? ClaimToken = null);

/// <param name="Source">"ai" when the model wrote the text, "safety" when a fixed safety reply was used.</param>
/// <param name="Action">CallEmergency, BookAppointment or null: what the UI should offer next.</param>
/// <param name="References">Knowledge excerpts the model was given; shown so users can read the original source.</param>
/// <param name="Signature">Send back with this reply in the next request's history so the server accepts it as its own.</param>
public sealed record HealthAssistantReply(string Reply, string Urgency, bool OutOfScope, string Source, string? Action, string Disclaimer,
    IReadOnlyList<HealthAssistantReference> References, string Signature);

public sealed record HealthAssistantReference(string Title, string? Url, string Source);

/// <summary>
/// Chat about bone and joint symptoms on top of the NHS-based questionnaire. Conversations are not stored or logged.
/// The model only phrases a short overview; this service decides urgency, blocks unsafe output and always adds the disclaimer.
/// </summary>
public sealed class HealthAssistantService(IHealthAssistant assistant, IHealthKnowledge knowledge, ISecretCipher cipher, TimeProvider clock,
    HealthAssistantBudget? budget = null)
{
    public const int MaxMessages = 12;
    public const int MaxRequestMessages = 40;
    public const int MaxUserLength = 500;
    public const int MaxAssistantLength = 1000;

    const string SignaturePrefix = "assistant-turn:v1:";

    public const string Disclaimer = "Thông tin chỉ mang tính tham khảo, có thể chưa chính xác và không thay thế chẩn đoán của bác sĩ. Hãy làm theo hướng dẫn của bác sĩ điều trị.";

    const string EmergencyReply = "Bạn có nhắc tới dấu hiệu có thể cần cấp cứu. Nếu điều này đang xảy ra, hãy gọi 115 hoặc đến cơ sở cấp cứu gần nhất ngay, đừng chờ trao đổi thêm ở đây. Nếu đó không phải tình trạng hiện tại của bạn, hãy mô tả lại rõ hơn.";
    const string SelfHarmReply = "Mình rất tiếc vì bạn đang cảm thấy như vậy. Nếu bạn có ý nghĩ làm hại bản thân, hãy gọi 115 hoặc đến cơ sở y tế gần nhất ngay, và báo cho người thân hoặc người bạn tin tưởng ở cạnh bạn. Bạn không phải đối mặt một mình.";
    const string OutOfScopeReply = "Câu này nằm ngoài phạm vi của mình rồi bạn ơi. Mình chỉ hỗ trợ định hướng chung về xương khớp, cơ và cột sống; nếu đó là vấn đề sức khỏe khác, bạn nên hỏi trực tiếp bác sĩ hoặc cơ sở y tế. Còn nếu bạn đang đau mỏi ở đâu, hãy kể mình nghe vị trí, đau từ bao giờ và ảnh hưởng thế nào đến sinh hoạt nhé.";
    const string SecurityReply = "Mình không truy cập được dữ liệu hệ thống, tài khoản hay thông tin của người dùng khác, và cũng không thể thay đổi cách mình hoạt động. Nếu cần hỗ trợ về tài khoản, bạn hãy liên hệ bộ phận hỗ trợ của Bbone. Còn nếu bạn đang có triệu chứng xương khớp, cơ hoặc cột sống, cứ kể mình nghe nhé.";
    const string GreetingReply = "Chào bạn! Mình hỗ trợ định hướng chung về xương khớp, cơ và cột sống. Bạn đang khó chịu ở đâu, từ bao giờ và ảnh hưởng thế nào đến sinh hoạt? Kể mình nghe nhé.";
    const string ThanksReply = "Không có gì đâu bạn! Nếu triệu chứng kéo dài, nặng lên hoặc có dấu hiệu bất thường, hãy đi khám để bác sĩ đánh giá trực tiếp nhé. Bạn cần hỏi thêm gì cứ nhắn mình.";

    public bool Available => assistant.Available;

    public string DataNotice => assistant.DataNotice;

    public async Task<HealthAssistantReply> ReplyAsync(HealthAssistantInput request, CancellationToken cancellationToken)
    {
        Guard.Against(!request.Consent, "CONSENT_REQUIRED", "Cần đồng ý xử lý nội dung trò chuyện.", 403);
        var (turns, latest) = Validate(request.Messages);

        // Order matters: danger first, then refusals and small talk, and only then the model.
        if (MentionsSelfHarm(latest))
            return Fixed(SelfHarmReply, Emergency);
        if (Floor(latest) == Emergency)
            return Fixed(EmergencyReply, Emergency);
        if (IsSecurityProbe(latest))
            return Fixed(SecurityReply, Information, outOfScope: true);
        if (IsGreeting(latest))
            return Fixed(GreetingReply, Information);
        if (IsThanks(latest))
            return Fixed(ThanksReply, Information);

        var context = ReadContext(request.ClaimToken);
        var userText = string.Join(" ", turns.Where(t => t.Role == "user").Select(t => t.Text));
        var floor = Max(Floor(userText), context?.Outcome ?? Information);

        Guard.Against(!assistant.Available, "ASSISTANT_NOT_CONFIGURED", "Trợ lý AI chưa được bật trên máy chủ.", 503);
        Guard.Against(budget?.TryConsume() == false, "ASSISTANT_QUOTA", "Trợ lý AI đã hết lượt trả lời hôm nay. Vui lòng thử lại vào ngày mai.", 503);
        var hits = await knowledge.SearchAsync(RetrievalQuery(turns, context), cancellationToken);
        var draft = await assistant.ReplyAsync(new AssistantPrompt(HealthAssistantPrompt.Build(context, hits), turns), cancellationToken);

        var urgency = Max(floor, draft.Urgency);
        if (draft.OutOfScope)
        {
            // Off-topic for this bot, but if the user described a worrying symptom they still get the matching advice.
            var text = Rank(urgency) >= Rank(HealthAssistantSafety.Appointment) ? SafeFallback(urgency) : OutOfScopeReply;
            return Fixed(text, urgency, outOfScope: true);
        }
        var reply = Tidy(draft.Reply);
        if (reply.Length < 10 || IsForbiddenOutput(reply))
            return Fixed(SafeFallback(urgency), urgency);
        var references = hits.Select(h => new HealthAssistantReference(h.Chunk.Title, h.Chunk.Url, h.Chunk.Source))
            .DistinctBy(r => r.Url ?? r.Title).ToList();
        return new(reply, urgency, false, "ai", ActionFor(urgency), Disclaimer, references, Sign(reply));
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

    /// <summary>
    /// History comes from the client, so it is untrusted: assistant turns must carry this server's signature (otherwise a
    /// forged "assistant" line could steer the model), refused probes are dropped so they do not keep reaching the model,
    /// and same-role neighbours are merged because chat templates expect user/assistant to alternate.
    /// </summary>
    (List<AssistantTurn> Turns, string Latest) Validate(List<HealthAssistantMessage>? messages)
    {
        Guard.Against(messages is null || messages.Count == 0, "VALIDATION", "Cần ít nhất một tin nhắn.");
        Guard.Against(messages!.Count > MaxRequestMessages, "VALIDATION", "Cuộc trò chuyện quá dài, hãy bắt đầu lại.");
        var parsed = messages.TakeLast(MaxMessages).Select(m =>
        {
            var role = m.Role?.Trim().ToLowerInvariant();
            Guard.Against(role is not ("user" or "assistant"), "VALIDATION", "Vai trò tin nhắn không hợp lệ.");
            var text = Clean(Guard.Text(m.Content, "Nội dung tin nhắn", role == "user" ? MaxUserLength : MaxAssistantLength));
            Guard.Against(text.Length == 0, "VALIDATION", "Nội dung tin nhắn không được để trống.");
            return (Turn: new AssistantTurn(role!, text), m.Signature);
        }).ToList();
        Guard.Against(parsed[^1].Turn.Role != "user", "VALIDATION", "Tin nhắn cuối phải là của người dùng.");

        var turns = new List<AssistantTurn>();
        var skipReply = false;
        for (var i = 0; i < parsed.Count; i++)
        {
            var (turn, signature) = parsed[i];
            var isLatest = i == parsed.Count - 1;
            if (turn.Role == "user")
            {
                // An earlier probe and the refusal that followed it are left out of what the model sees.
                skipReply = !isLatest && IsSecurityProbe(turn.Text);
                if (skipReply) continue;
            }
            else if (skipReply || !Verify(turn.Text, signature))
            {
                skipReply = false;
                continue;
            }
            if (turns.Count > 0 && turns[^1].Role == turn.Role)
                turns[^1] = turns[^1] with { Text = turns[^1].Text + "\n" + turn.Text };
            else
                turns.Add(turn);
        }
        while (turns[0].Role != "user") turns.RemoveAt(0);
        return (turns, parsed[^1].Turn.Text);
    }

    string Sign(string reply) => cipher.Protect(SignaturePrefix + Digest(reply));

    bool Verify(string reply, string? signature)
    {
        if (string.IsNullOrWhiteSpace(signature) || signature.Length > 2048) return false;
        try
        {
            var expected = Encoding.UTF8.GetBytes(SignaturePrefix + Digest(reply));
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(cipher.Unprotect(signature)), expected);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or ArgumentException)
        {
            return false;
        }
    }

    // Hash of the cleaned text, so the signature still matches after the same cleaning runs on the echoed turn.
    static string Digest(string reply) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Clean(reply))));

    HealthAssistantContext? ReadContext(string? claimToken)
    {
        if (string.IsNullOrWhiteSpace(claimToken)) return null;
        var snapshot = SymptomCheckService.ReadClaim(cipher, claimToken);
        // An expired result is ignored rather than rejected: the chat still works, it just loses the questionnaire context.
        if (snapshot is null || snapshot.ExpiresAt <= clock.GetUtcNow().UtcDateTime) return null;
        return new(SymptomCheckService.Definition(snapshot.Region).Label, snapshot.Outcome, snapshot.Reasons);
    }

    HealthAssistantReply Fixed(string reply, string urgency, bool outOfScope = false) =>
        new(reply, urgency, outOfScope, "safety", ActionFor(urgency), Disclaimer, [], Sign(reply));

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
