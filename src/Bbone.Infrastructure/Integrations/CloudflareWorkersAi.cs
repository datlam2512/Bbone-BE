using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

/// <summary>
/// Cloudflare Workers AI through its OpenAI-compatible endpoints. The host is fixed so the API token can only
/// ever be sent to api.cloudflare.com; only the account id and model names come from configuration.
/// </summary>
public static class CloudflareWorkersAi
{
    public const string Host = "https://api.cloudflare.com/";

    public static string BasePath(HealthAssistantOptions settings) => $"client/v4/accounts/{Uri.EscapeDataString(settings.AccountId)}/ai/v1/";

    public static HttpRequestMessage Request(HealthAssistantOptions settings, string path, object body, JsonSerializerOptions json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, BasePath(settings) + path) { Content = JsonContent.Create(body, options: json) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiToken);
        return request;
    }

    /// <summary>
    /// Extracts only the numeric/short error codes from a Cloudflare error body (v4 envelope "errors" or OpenAI-style "error"),
    /// never the messages, so logs say what went wrong without risking echoed user content.
    /// </summary>
    public static async Task<string> ErrorCodesAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var root = document.RootElement;
            var codes = new List<string>();
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
                codes.AddRange(errors.EnumerateArray().Select(Code));
            if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
                codes.Add(Code(error));
            return codes.Count == 0 ? "none" : string.Join(",", codes.Where(c => c.Length > 0).Take(5));
        }
        catch (JsonException)
        {
            return "unparseable";
        }

        static string Code(JsonElement item) => item.ValueKind == JsonValueKind.Object && item.TryGetProperty("code", out var code)
            ? code.ToString() is { Length: <= 40 } text ? text : "" : "";
    }

    /// <summary>Quota exhaustion and throttling surface as 429; everything else is a generic outage for the user.</summary>
    public static BusinessException Failure(HttpStatusCode status) => status == HttpStatusCode.TooManyRequests
        ? new("ASSISTANT_QUOTA", "Trợ lý AI đã hết lượt xử lý tạm thời. Vui lòng thử lại sau.", 503)
        : new("ASSISTANT_UNAVAILABLE", "Trợ lý AI tạm thời không phản hồi. Vui lòng thử lại.", 503);
}

public sealed partial class CloudflareHealthAssistant(HttpClient client, HealthAssistantGate gate,
    IOptions<HealthAssistantOptions> options, ILogger<CloudflareHealthAssistant> logger) : IHealthAssistant
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public bool Available => true;

    public string DataNotice => "Nội dung được gửi tới Cloudflare Workers AI để xử lý; Bbone không lưu lại nội dung trò chuyện.";

    // Hosted models have no cold start to hide.
    public Task WarmUpAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task<AssistantDraft> ReplyAsync(AssistantPrompt prompt, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!await gate.Slots.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken))
            throw new BusinessException("ASSISTANT_BUSY", "Trợ lý đang bận, vui lòng thử lại sau ít giây.", 503);
        try
        {
            // One shared deadline for every attempt, so a fallback never pushes the reply past the web client timeout.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
            var models = new[] { settings.Model, settings.FallbackModel }
                .Where(m => !string.IsNullOrWhiteSpace(m)).Distinct(StringComparer.Ordinal).ToArray();
            BusinessException? last = null;
            foreach (var model in models)
            {
                try
                {
                    return await AttemptAsync(model, prompt, settings, timeout.Token);
                }
                catch (BusinessException ex) when (ex.Code == "ASSISTANT_QUOTA")
                {
                    throw; // Another model draws from the same daily allowance.
                }
                catch (Exception ex) when (ex is BusinessException or HttpRequestException or JsonException
                    || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested && !timeout.IsCancellationRequested))
                {
                    logger.LogWarning("Health assistant model {Model} failed: {Error}", model, ex is BusinessException b ? b.Code : ex.GetType().Name);
                    last = ex as BusinessException;
                }
            }
            throw last ?? new BusinessException("ASSISTANT_UNAVAILABLE", "Trợ lý AI tạm thời không phản hồi. Vui lòng thử lại.", 503);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Health assistant timed out after {Seconds} s", settings.TimeoutSeconds);
            throw new BusinessException("ASSISTANT_UNAVAILABLE", "Trợ lý AI tạm thời không phản hồi. Vui lòng thử lại.", 503);
        }
        finally
        {
            gate.Slots.Release();
        }
    }

    async Task<AssistantDraft> AttemptAsync(string model, AssistantPrompt prompt, HealthAssistantOptions settings, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var messages = new List<object> { new { role = "system", content = prompt.System } };
        messages.AddRange(prompt.Turns.Select(t => new { role = t.Role, content = t.Text }));
        // JSON mode is only offered on a few Workers AI models, so the prompt asks for JSON and Parse tolerates plain text.
        // Reasoning models spend output tokens before answering; too small a cap leaves the answer empty.
        var body = new { model, messages, max_tokens = Math.Max(settings.MaxOutputTokens, 1024), temperature = settings.Temperature };
        using var request = CloudflareWorkersAi.Request(settings, "chat/completions", body, Json);
        using var response = await client.SendAsync(request, cancellationToken);
        // Never log prompts, replies or provider messages: they can contain health information. Codes and sizes only.
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Health assistant model {Model} rejected with {Status} (codes {Codes}) in {ElapsedMs} ms",
                model, (int)response.StatusCode, await CloudflareWorkersAi.ErrorCodesAsync(response, cancellationToken), watch.ElapsedMilliseconds);
            throw CloudflareWorkersAi.Failure(response.StatusCode);
        }
        var payload = await response.Content.ReadFromJsonAsync<ChatResponse>(Json, cancellationToken);
        var choice = payload?.Choices?.FirstOrDefault();
        var content = Text(choice?.Message?.Content);
        logger.LogInformation("Health assistant model {Model} answered in {ElapsedMs} ms: finish {Finish}, content {ContentLength} chars, reasoning {ReasoningLength} chars",
            model, watch.ElapsedMilliseconds, choice?.FinishReason ?? "none", content.Length, Text(choice?.Message?.ReasoningContent).Length);
        return Parse(content);
    }

    /// <summary>Message content may be a string, a JSON object (JSON mode) or an array of text parts depending on the model.</summary>
    static string Text(JsonElement? element) => element switch
    {
        null => "",
        { ValueKind: JsonValueKind.String } e => e.GetString() ?? "",
        { ValueKind: JsonValueKind.Object } e when e.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String => text.GetString() ?? "",
        { ValueKind: JsonValueKind.Object } e => e.GetRawText(),
        { ValueKind: JsonValueKind.Array } e => string.Concat(e.EnumerateArray().Select(part => Text(part))),
        _ => ""
    };

    /// <summary>
    /// Prefers the requested JSON. A plain-text answer is still usable because urgency floors, output filtering and the
    /// disclaimer are applied by HealthAssistantService; broken JSON fragments are rejected rather than shown.
    /// </summary>
    public static AssistantDraft Parse(string? content)
    {
        content = (content ?? "").Trim();
        if (content.Contains('{')) return OllamaHealthAssistant.Parse(StripCodeFence(content));
        if (content.Length == 0) throw new JsonException("Empty model output.");
        return ParseKeyValues(content) ?? new AssistantDraft(content, HealthAssistantSafety.Information, false);
    }

    /// <summary>
    /// Some models ignore the JSON request and answer "reply: … / urgency: … / outOfScope: true". Read those fields
    /// instead of showing them to the user. Returns null when the text has no such fields (a normal plain answer).
    /// </summary>
    static AssistantDraft? ParseKeyValues(string content)
    {
        var reply = ReplyField().Match(content);
        var urgency = UrgencyField().Match(content);
        var outOfScope = OutOfScopeField().Match(content);
        if (!reply.Success && !urgency.Success && !outOfScope.Success) return null;
        var isOutOfScope = outOfScope.Success && outOfScope.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
        var text = reply.Success ? reply.Groups[1].Value.Trim().Trim('"') : "";
        // Fields without any answer text are only usable when they mark the question as off-topic.
        if (text.Length == 0 && !isOutOfScope) throw new JsonException("Model returned fields without a reply.");
        return new AssistantDraft(text, urgency.Success ? urgency.Groups[1].Value : HealthAssistantSafety.Information, isOutOfScope);
    }

    static string StripCodeFence(string content) => content.Replace("```json", "").Replace("```", "");

    [GeneratedRegex(@"""?reply""?\s*[:=]\s*(.+?)(?=\r?\n\s*""?(urgency|outOfScope)""?\s*[:=]|\z)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ReplyField();

    [GeneratedRegex(@"""?urgency""?\s*[:=]\s*""?(Information|Appointment|Urgent|Emergency)", RegexOptions.IgnoreCase)]
    private static partial Regex UrgencyField();

    [GeneratedRegex(@"""?outOfScope""?\s*[:=]\s*""?(true|false)", RegexOptions.IgnoreCase)]
    private static partial Regex OutOfScopeField();

    sealed record ChatResponse(ChatChoice[]? Choices);
    sealed record ChatChoice(ChatMessage? Message, [property: JsonPropertyName("finish_reason")] string? FinishReason);
    sealed record ChatMessage(string? Role, JsonElement? Content, [property: JsonPropertyName("reasoning_content")] JsonElement? ReasoningContent);
}

public sealed class CloudflareTextEmbedder(HttpClient client, IOptions<HealthAssistantOptions> options,
    ILogger<CloudflareTextEmbedder> logger) : ITextEmbedder
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public bool Available => !string.IsNullOrWhiteSpace(options.Value.EmbeddingModel);

    public async Task<float[]> EmbedQueryAsync(string query, CancellationToken cancellationToken) =>
        (await EmbedAsync([options.Value.QueryPrefix + query], cancellationToken)).FirstOrDefault() ?? [];

    public Task<float[][]> EmbedDocumentsAsync(IReadOnlyList<KnowledgeChunk> documents, CancellationToken cancellationToken) =>
        EmbedAsync(documents.Select(d => options.Value.DocumentPrefix.Replace("{title}", d.Title) + d.Text).ToArray(), cancellationToken);

    async Task<float[][]> EmbedAsync(string[] input, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
        using var request = CloudflareWorkersAi.Request(settings, "embeddings", new { model = settings.EmbeddingModel, input }, Json);
        using var response = await client.SendAsync(request, timeout.Token);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Embedding provider rejected the call with {Status} (codes {Codes})",
                (int)response.StatusCode, await CloudflareWorkersAi.ErrorCodesAsync(response, timeout.Token));
            throw CloudflareWorkersAi.Failure(response.StatusCode);
        }
        var payload = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(Json, timeout.Token);
        var vectors = (payload?.Data ?? []).OrderBy(d => d.Index).Select(d => d.Embedding ?? []).ToArray();
        if (vectors.Length != input.Length) throw new JsonException("Embedding count does not match input count.");
        return vectors;
    }

    sealed record EmbeddingResponse(EmbeddingItem[]? Data);
    sealed record EmbeddingItem(int Index, float[]? Embedding);
}
