using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

public sealed class HealthAssistantOptions
{
    /// <summary>Disabled, Ollama (self-hosted) or Cloudflare (Workers AI).</summary>
    public string Provider { get; set; } = "Disabled";
    /// <summary>Tried once when the main model errors or answers empty (Cloudflare). Empty disables the fallback.</summary>
    public string FallbackModel { get; set; } = "";
    /// <summary>Cloudflare account id; Cloudflare provider only.</summary>
    public string AccountId { get; set; } = "";
    /// <summary>Cloudflare API token with Workers AI permission. Set via environment/secret store, never in appsettings.</summary>
    public string ApiToken { get; set; } = "";
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "qwen3:4b";
    /// <summary>First call loads the model into memory (tens of seconds on a laptop). Keep below the web client's 60 s timeout.</summary>
    public int TimeoutSeconds { get; set; } = 40;
    public double Temperature { get; set; } = 0.2;
    public int MaxOutputTokens { get; set; } = 400;
    public string KeepAlive { get; set; } = "30m";
    /// <summary>false turns off reasoning on thinking models (qwen3); null omits the field for models without it.</summary>
    public bool? Think { get; set; } = false;
    public int MaxConcurrency { get; set; } = 2;
    /// <summary>Ollama embedding model for retrieval; empty disables references (chat still works).</summary>
    public string EmbeddingModel { get; set; } = "embeddinggemma";
    /// <summary>Model-specific task prefixes (embeddinggemma wants them; bge-m3 does not). Empty by default.</summary>
    public string QueryPrefix { get; set; } = "";
    public string DocumentPrefix { get; set; } = "";
    public bool WarmUpOnStart { get; set; } = true;
    /// <summary>Site-wide model calls per UTC day; 0 = unlimited. Cloudflare defaults to 300 to protect the free quota.</summary>
    public int DailyLimit { get; set; }
}

/// <summary>Limits parallel generations so a local GPU is not oversubscribed; extra requests fail fast with 503.</summary>
public sealed class HealthAssistantGate(IOptions<HealthAssistantOptions> options) : IDisposable
{
    public SemaphoreSlim Slots { get; } = new(Math.Max(1, options.Value.MaxConcurrency));
    public void Dispose() => Slots.Dispose();
}

public sealed class OllamaHealthAssistant(HttpClient client, HealthAssistantGate gate,
    IOptions<HealthAssistantOptions> options, ILogger<OllamaHealthAssistant> logger) : IHealthAssistant
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // Ollama constrains generation to this JSON schema (structured outputs).
    static readonly object Schema = new
    {
        type = "object",
        properties = new
        {
            reply = new { type = "string" },
            urgency = new { type = "string", @enum = new[] { "Information", "Appointment", "Urgent", "Emergency" } },
            outOfScope = new { type = "boolean" }
        },
        required = new[] { "reply", "urgency", "outOfScope" }
    };

    public bool Available => true;

    public string DataNotice => "Nội dung được xử lý trên máy chủ AI do Bbone tự vận hành và không được lưu lại.";

    public async Task WarmUpAsync(CancellationToken cancellationToken)
    {
        // An empty chat request makes Ollama load the model and keep it resident for keep_alive.
        var settings = options.Value;
        using var response = await client.PostAsJsonAsync("api/chat",
            new { model = settings.Model, messages = Array.Empty<object>(), keep_alive = settings.KeepAlive }, Json, cancellationToken);
        logger.LogInformation("Health assistant model warm-up finished with {Status}", (int)response.StatusCode);
    }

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
            var body = new
            {
                model = settings.Model,
                stream = false,
                think = settings.Think,
                keep_alive = settings.KeepAlive,
                format = Schema,
                options = new { temperature = settings.Temperature, num_predict = settings.MaxOutputTokens },
                messages
            };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
            using var response = await client.PostAsJsonAsync("api/chat", body, Json, timeout.Token);
            // Never log prompts or replies: they contain health information.
            logger.LogInformation("Health assistant call finished with {Status} in {ElapsedMs} ms", (int)response.StatusCode, watch.ElapsedMilliseconds);
            Guard.Against(!response.IsSuccessStatusCode, "ASSISTANT_UNAVAILABLE", "Trợ lý AI tạm thời không phản hồi.", 503);
            var payload = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(Json, timeout.Token);
            return Parse(payload?.Message?.Content);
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

    public static AssistantDraft Parse(string? content)
    {
        content ??= "";
        // Thinking models can still prefix <think>…</think>; the JSON object is what we need.
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start < 0 || end <= start) throw new JsonException("No JSON object in model output.");
        var draft = JsonSerializer.Deserialize<AssistantDraft>(content[start..(end + 1)], Json)
            ?? throw new JsonException("Empty model output.");
        return draft with { Reply = draft.Reply ?? "", Urgency = draft.Urgency ?? "Information" };
    }

    sealed record OllamaChatResponse(OllamaMessage? Message);
    sealed record OllamaMessage(string? Role, string? Content);
}

public sealed class OllamaTextEmbedder(HttpClient client, IOptions<HealthAssistantOptions> options) : ITextEmbedder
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
        using var response = await client.PostAsJsonAsync("api/embed",
            new { model = settings.EmbeddingModel, input, keep_alive = settings.KeepAlive, truncate = true }, Json, timeout.Token);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<EmbedResponse>(Json, timeout.Token);
        var vectors = payload?.Embeddings ?? [];
        if (vectors.Length != input.Length) throw new JsonException("Embedding count does not match input count.");
        return vectors;
    }

    sealed record EmbedResponse(float[][]? Embeddings);
}

/// <summary>Loads the chat and embedding models and builds the vector index right after startup.</summary>
public sealed class HealthAssistantWarmup(IServiceScopeFactory scopes, IOptions<HealthAssistantOptions> options,
    ILogger<HealthAssistantWarmup> logger) : Microsoft.Extensions.Hosting.BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.WarmUpOnStart) return;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var assistant = scope.ServiceProvider.GetRequiredService<IHealthAssistant>();
            var knowledge = scope.ServiceProvider.GetRequiredService<HealthKnowledgeRetriever>();
            var watch = Stopwatch.StartNew();
            await Task.WhenAll(assistant.WarmUpAsync(stoppingToken), knowledge.WarmUpAsync(stoppingToken));
            logger.LogInformation("Health assistant warm-up done in {ElapsedMs} ms", watch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            // Ollama may simply not be running yet; requests will retry lazily.
            logger.LogWarning("Health assistant warm-up skipped: {Error}", ex.GetType().Name);
        }
    }
}

public sealed class DisabledHealthAssistant : IHealthAssistant
{
    public bool Available => false;

    public string DataNotice => "";

    public Task WarmUpAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<AssistantDraft> ReplyAsync(AssistantPrompt prompt, CancellationToken cancellationToken) =>
        throw new BusinessException("ASSISTANT_NOT_CONFIGURED", "Trợ lý AI chưa được bật trên máy chủ.", 503);
}
