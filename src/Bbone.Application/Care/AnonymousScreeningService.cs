using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Application;

public sealed record AnonymousScreeningInput(Guid DefinitionId, Dictionary<string, string> Answers, bool Consent, string PolicyVersion);
public sealed record ScreeningClaimRequest(string ClaimToken, bool Consent, bool SharedWithDoctor);
public sealed record ScreeningClaim(Guid Id, Guid DefinitionId, string Region, int Revision, Dictionary<string, string> Answers,
    string Level, string Advice, string PolicyVersion, DateTime ExpiresAt);

public sealed class AnonymousScreeningService(IBboneDb database, IActor actor, ISecretCipher cipher,
    ApplicationOperations operations, TimeProvider clock, IOptions<BusinessOptions> options)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<object> AssessAsync(AnonymousScreeningInput request, CancellationToken cancellationToken)
    {
        Guard.Against(!options.Value.ScreeningEnabled, "SCREENING_DISABLED", "Sàng lọc chưa được duyệt bật.", 503);
        Guard.Against(!request.Consent, "CONSENT_REQUIRED", "Cần đồng ý xử lý dữ liệu sàng lọc.", 403);
        var policy = Guard.Text(request.PolicyVersion, "Phiên bản đồng ý", 80);
        var definition = Guard.Found(await database.ScreeningDefinitions.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.DefinitionId && x.Published && x.ApprovedBy != null, cancellationToken));
        var questions = JsonSerializer.Deserialize<ScreeningQuestion[]>(definition.QuestionsJson, Json)!;
        var answers = ScreeningEngine.Normalize(questions, request.Answers);
        var rules = JsonSerializer.Deserialize<ScreeningRule[]>(definition.RulesJson, Json)!;
        var rule = rules.FirstOrDefault(r => r.Matches.All(m => answers.TryGetValue(m.Key, out var value) && value == m.Value));
        Guard.Against(rule == null, "UNABLE_TO_ASSESS", "Chưa có quy tắc phù hợp.", 422);
        var snapshot = new ScreeningClaim(Guid.NewGuid(), definition.Id, definition.Region, definition.Revision, answers,
            rule!.Level, rule.Advice + "\n" + definition.Advice, policy, clock.GetUtcNow().UtcDateTime.AddHours(1));
        // Anonymous health data is not written to the database until the user explicitly claims it.
        return new { snapshot.Id, snapshot.Level, snapshot.Advice, rule.Priority, rule.ServiceIds, rule.ArticleSlugs,
            expiresAt = snapshot.ExpiresAt, claimToken = cipher.Protect(JsonSerializer.Serialize(snapshot, Json)) };
    }

    public Task<ScreeningResult> ClaimAsync(ScreeningClaimRequest request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("claim-screening", key, request, async () =>
        {
            Guard.Against(!request.Consent, "CONSENT_REQUIRED", "Cần đồng ý lưu kết quả.", 403);
            ScreeningClaim snapshot;
            try { snapshot = JsonSerializer.Deserialize<ScreeningClaim>(cipher.Unprotect(request.ClaimToken), Json)!; }
            catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException)
            { throw new BusinessException("INVALID_CLAIM", "Mã lưu kết quả không hợp lệ."); }
            Guard.Against(snapshot == null || snapshot.ExpiresAt <= clock.GetUtcNow().UtcDateTime, "CLAIM_EXPIRED", "Mã lưu kết quả đã hết hạn.", 410);
            var previous = await database.ScreeningResults.FindAsync([snapshot!.Id], cancellationToken);
            if (previous != null)
            {
                Guard.Against(previous.UserId != actor.UserId, "INVALID_CLAIM", "Kết quả đã được lưu.", 409);
                return previous;
            }
            database.Consents.Add(new Consent { UserId = actor.UserId, Purpose = "HealthScreening", PolicyVersion = snapshot.PolicyVersion, Granted = true });
            var result = new ScreeningResult
            {
                Id = snapshot.Id, UserId = actor.UserId, DefinitionId = snapshot.DefinitionId, Region = snapshot.Region,
                Revision = snapshot.Revision, AnswersJson = JsonSerializer.Serialize(snapshot.Answers, Json),
                Level = snapshot.Level, AdviceSnapshot = snapshot.Advice, SharedWithDoctor = request.SharedWithDoctor
            };
            database.ScreeningResults.Add(result);
            operations.RecordAudit("AnonymousScreeningClaimed", result);
            return result;
        }, cancellationToken);
}
