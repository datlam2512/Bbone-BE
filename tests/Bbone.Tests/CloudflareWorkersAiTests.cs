using System.Net;
using System.Text;
using System.Text.Json;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Integrations;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Bbone.Tests;

public sealed class CloudflareWorkersAiTests
{
    sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? RequestBody { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    static readonly IOptions<HealthAssistantOptions> Settings = Options.Create(new HealthAssistantOptions
    {
        Provider = "Cloudflare", AccountId = "acc123", ApiToken = "token-xyz", Model = "@cf/google/gemma-4-26b-a4b-it",
        EmbeddingModel = "@cf/baai/bge-m3", QueryPrefix = "", DocumentPrefix = ""
    });

    static HttpClient Client(StubHandler handler) => new(handler) { BaseAddress = new Uri(CloudflareWorkersAi.Host) };

    static Task<AssistantDraft> Chat(StubHandler handler)
    {
        var gate = new HealthAssistantGate(Settings);
        var assistant = new CloudflareHealthAssistant(Client(handler), gate, Settings, NullLogger<CloudflareHealthAssistant>.Instance);
        return assistant.ReplyAsync(new AssistantPrompt("rules", [new("user", "Đau gối")]), default);
    }

    static string Completion(string content) =>
        JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } });

    [Fact]
    public async Task Chat_calls_the_fixed_host_with_bearer_token_and_parses_json_reply()
    {
        var handler = new StubHandler(HttpStatusCode.OK,
            Completion("```json\n{\"reply\":\"Nên nghỉ ngơi và đi khám nếu không đỡ.\",\"urgency\":\"Appointment\",\"outOfScope\":false}\n```"));

        var draft = await Chat(handler);

        Assert.Equal("https://api.cloudflare.com/client/v4/accounts/acc123/ai/v1/chat/completions", handler.Request!.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization!.Scheme);
        Assert.Equal("token-xyz", handler.Request.Headers.Authorization.Parameter);
        Assert.Contains("\"model\":\"@cf/google/gemma-4-26b-a4b-it\"", handler.RequestBody);
        Assert.Equal("Appointment", draft.Urgency);
    }

    [Fact]
    public async Task Plain_text_reply_is_accepted_but_broken_json_is_not()
    {
        var plain = await Chat(new StubHandler(HttpStatusCode.OK, Completion("Bạn nên đi khám nếu đau kéo dài.")));
        Assert.Equal("Information", plain.Urgency);

        var broken = await Assert.ThrowsAsync<BusinessException>(() => Chat(new StubHandler(HttpStatusCode.OK, Completion("{\"reply\": \"cắt giữa"))));
        Assert.Equal(503, broken.Status);
    }

    sealed class SequenceHandler(params (HttpStatusCode Status, string Body)[] responses) : HttpMessageHandler
    {
        int next;
        public List<string> Bodies { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            var (status, body) = responses[Math.Min(next++, responses.Length - 1)];
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    static Task<AssistantDraft> ChatWithFallback(HttpMessageHandler handler)
    {
        var settings = Options.Create(new HealthAssistantOptions
        {
            Provider = "Cloudflare", AccountId = "acc123", ApiToken = "token-xyz",
            Model = "@cf/google/gemma-4-26b-a4b-it", FallbackModel = "@cf/meta/llama-4-scout-17b-16e-instruct"
        });
        var assistant = new CloudflareHealthAssistant(new HttpClient(handler) { BaseAddress = new Uri(CloudflareWorkersAi.Host) },
            new HealthAssistantGate(settings), settings, NullLogger<CloudflareHealthAssistant>.Instance);
        return assistant.ReplyAsync(new AssistantPrompt("rules", [new("user", "Đau gối")]), default);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "{\"errors\":[{\"code\":5007,\"message\":\"No such model\"}]}")]
    [InlineData(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":null,\"reasoning_content\":\"...\"},\"finish_reason\":\"length\"}]}")]
    public async Task Fallback_model_answers_when_the_main_model_fails_or_is_empty(HttpStatusCode status, string firstBody)
    {
        var handler = new SequenceHandler((status, firstBody), (HttpStatusCode.OK, Completion("Bạn nên nghỉ ngơi và đi khám nếu không đỡ.")));

        var draft = await ChatWithFallback(handler);

        Assert.Equal("Bạn nên nghỉ ngơi và đi khám nếu không đỡ.", draft.Reply);
        Assert.Contains("gemma-4", handler.Bodies[0]);
        Assert.Contains("llama-4-scout", handler.Bodies[1]);
        Assert.Contains("\"max_tokens\":1024", handler.Bodies[0]);
    }

    [Fact]
    public async Task Array_content_parts_are_joined_and_quota_errors_skip_the_fallback()
    {
        var parts = "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":[{\"type\":\"text\",\"text\":\"Nên đi \"},{\"type\":\"text\",\"text\":\"khám bác sĩ.\"}]}}]}";
        Assert.Equal("Nên đi khám bác sĩ.", (await ChatWithFallback(new SequenceHandler((HttpStatusCode.OK, parts)))).Reply);

        var quota = new SequenceHandler((HttpStatusCode.TooManyRequests, "{}"), (HttpStatusCode.OK, Completion("không được gọi")));
        var error = await Assert.ThrowsAsync<BusinessException>(() => ChatWithFallback(quota));
        Assert.Equal("ASSISTANT_QUOTA", error.Code);
        Assert.Single(quota.Bodies);
    }

    [Fact]
    public void Key_value_answers_are_read_as_fields_instead_of_shown()
    {
        var offTopic = CloudflareHealthAssistant.Parse("outOfScope: true");
        Assert.True(offTopic.OutOfScope);

        var fields = CloudflareHealthAssistant.Parse("reply: Bạn nên đi khám nếu đau kéo dài.\nurgency: Appointment\noutOfScope: false");
        Assert.Equal("Bạn nên đi khám nếu đau kéo dài.", fields.Reply);
        Assert.Equal("Appointment", fields.Urgency);
        Assert.False(fields.OutOfScope);

        Assert.Throws<JsonException>(() => CloudflareHealthAssistant.Parse("urgency: Information"));
        Assert.Equal("Nghỉ ngơi và theo dõi thêm.", CloudflareHealthAssistant.Parse("Nghỉ ngơi và theo dõi thêm.").Reply);
    }

    [Theory]
    [InlineData("outOfScope: true")]
    [InlineData("Nên đi khám. urgency: Information")]
    public void Leaked_format_fields_are_never_shown(string reply) =>
        Assert.True(HealthAssistantSafety.IsForbiddenOutput(reply));

    [Fact]
    public async Task Quota_exhaustion_maps_to_a_friendly_503()
    {
        var error = await Assert.ThrowsAsync<BusinessException>(() => Chat(new StubHandler(HttpStatusCode.TooManyRequests, "{}")));
        Assert.Equal("ASSISTANT_QUOTA", error.Code);
        Assert.Equal(503, error.Status);
    }

    [Fact]
    public async Task Embeddings_are_returned_in_input_order()
    {
        var handler = new StubHandler(HttpStatusCode.OK, JsonSerializer.Serialize(new
        {
            data = new[] { new { index = 1, embedding = new[] { 0f, 1f } }, new { index = 0, embedding = new[] { 1f, 0f } } }
        }));
        var embedder = new CloudflareTextEmbedder(Client(handler), Settings, NullLogger<CloudflareTextEmbedder>.Instance);

        var vectors = await embedder.EmbedDocumentsAsync([HealthKnowledge.BuiltIn[0], HealthKnowledge.BuiltIn[1]], default);

        Assert.EndsWith("/ai/v1/embeddings", handler.Request!.RequestUri!.AbsolutePath);
        Assert.Equal([1f, 0f], vectors[0]);
        Assert.Equal([0f, 1f], vectors[1]);
    }
}
