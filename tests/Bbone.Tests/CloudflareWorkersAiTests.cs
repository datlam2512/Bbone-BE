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
        var embedder = new CloudflareTextEmbedder(Client(handler), Settings);

        var vectors = await embedder.EmbedDocumentsAsync([HealthKnowledge.BuiltIn[0], HealthKnowledge.BuiltIn[1]], default);

        Assert.EndsWith("/ai/v1/embeddings", handler.Request!.RequestUri!.AbsolutePath);
        Assert.Equal([1f, 0f], vectors[0]);
        Assert.Equal([0f, 1f], vectors[1]);
    }
}
