using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

    /// <summary>Quota exhaustion and throttling surface as 429; everything else is a generic outage for the user.</summary>
    public static BusinessException Failure(HttpStatusCode status) => status == HttpStatusCode.TooManyRequests
        ? new("ASSISTANT_QUOTA", "Trợ lý AI đã hết lượt xử lý tạm thời. Vui lòng thử lại sau.", 503)
        : new("ASSISTANT_UNAVAILABLE", "Trợ lý AI tạm thời không phản hồi. Vui lòng thử lại.", 503);
}

public sealed class CloudflareHealthAssistant(HttpClient client, HealthAssistantGate gate,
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
        var watch = Stopwatch.StartNew();
        try
        {
            var messages = new List<object> { new { role = "system", content = prompt.System } };
            messages.AddRange(prompt.Turns.Select(t => new { role = t.Role, content = t.Text }));
            // JSON mode is only offered on a few Workers AI models, so the prompt asks for JSON and Parse tolerates plain text.
            var body = new { model = settings.Model, messages, max_tokens = settings.MaxOutputTokens, temperature = settings.Temperature };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
            using var request = CloudflareWorkersAi.Request(settings, "chat/completions", body, Json);
            using var response = await client.SendAsync(request, timeout.Token);
            // Never log prompts, replies or provider bodies: they contain health information.
            logger.LogInformation("Health assistant call finished with {Status} in {ElapsedMs} ms", (int)response.StatusCode, watch.ElapsedMilliseconds);
            if (!response.IsSuccessStatusCode) throw CloudflareWorkersAi.Failure(response.StatusCode);
            var payload = await response.Content.ReadFromJsonAsync<ChatResponse>(Json, timeout.Token);
            return Parse(payload?.Choices?.FirstOrDefault()?.Message?.Content);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("Health assistant call failed after {ElapsedMs} ms: {Error}", watch.ElapsedMilliseconds, ex.GetType().Name);
            throw new BusinessException("ASSISTANT_UNAVAILABLE", "Trợ lý AI tạm thời không phản hồi. Vui lòng thử lại.", 503);
        }
        finally
        {
            gate.Slots.Release();
        }
    }

    /// <summary>
    /// Prefers the requested JSON. A plain-text answer is still usable because urgency floors, output filtering and the
    /// disclaimer are applied by HealthAssistantService; broken JSON fragments are rejected rather than shown.
    /// </summary>
    public static AssistantDraft Parse(string? content)
    {
        content = (content ?? "").Trim();
        if (content.Contains('{')) return OllamaHealthAssistant.Parse(StripCodeFence(content));
        if (content.Length == 0) throw new JsonException("Empty model output.");
        return new AssistantDraft(content, HealthAssistantSafety.Information, false);
    }

    static string StripCodeFence(string content) => content.Replace("```json", "").Replace("```", "");

    sealed record ChatResponse(ChatChoice[]? Choices);
    sealed record ChatChoice(ChatMessage? Message);
    sealed record ChatMessage(string? Role, string? Content);
}

public sealed class CloudflareTextEmbedder(HttpClient client, IOptions<HealthAssistantOptions> options) : ITextEmbedder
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
        if (!response.IsSuccessStatusCode) throw CloudflareWorkersAi.Failure(response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(Json, timeout.Token);
        var vectors = (payload?.Data ?? []).OrderBy(d => d.Index).Select(d => d.Embedding ?? []).ToArray();
        if (vectors.Length != input.Length) throw new JsonException("Embedding count does not match input count.");
        return vectors;
    }

    sealed record EmbeddingResponse(EmbeddingItem[]? Data);
    sealed record EmbeddingItem(int Index, float[]? Embedding);
}
