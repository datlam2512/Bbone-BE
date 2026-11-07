using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;

namespace Bbone.Tests;

public sealed class CareTests : IAsyncLifetime
{
    readonly ApiFixture f = new(screening: true);
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public Task InitializeAsync() => f.InitializeAsync();

    public Task DisposeAsync()
    {
        f.Dispose();
        return Task.CompletedTask;
    }

    static async Task<T> Read<T>(HttpResponseMessage request)
    {
        var body = await request.Content.ReadAsStringAsync();
        Assert.True(request.IsSuccessStatusCode, $"{request.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }

    static Task<HttpResponseMessage> Post(HttpClient c, string path, object value, string? key = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1" + path)
        {
            Content = JsonContent.Create(value, options: Json)
        };
        if (key != null)
        {
            req.Headers.Add("Idempotency-Key", key);
        }

        return c.SendAsync(req);
    }

    static ScreeningInput Definition(int revision) => new(
        "synthetic-demo",
        "Synthetic test only",
        [new("q1", "Test choice", ["a", "b"])],
        [new(new() { {
            "q1",
            "a"
        } }, "SyntheticA", "Test only advice " + revision), new(new() { {
            "q1",
            "b"
        } }, "SyntheticB", "Test only")],
        [new(new() { {
            "q1",
            "a"
        } }, "SyntheticA"), new(new() { {
            "q1",
            "b"
        } }, "SyntheticB")],
        "No medical use",
        revision
    );

    [Fact]
    public async Task Screening_requires_consent_independent_review_and_preserves_snapshot()
    {
        var author = await f.ClientAsync(await f.UserAsync(Roles.Doctor));
        var reviewer = await f.ClientAsync(await f.UserAsync(Roles.Doctor));
        var patient = await f.ClientAsync(await f.UserAsync());
        var first = await Read<ScreeningDefinition>(await Post(author, "/admin/screening/definitions", Definition(1)));
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await Post(author, $"/admin/screening/definitions/{first.Id}/publish", new { version = first.Version })).StatusCode
        );
        first = await Read<ScreeningDefinition>(await Post(reviewer, $"/admin/screening/definitions/{first.Id}/publish", new { version = first.Version }));
        var answers = new ScreeningSubmit(first.Id, new() { {
            "q1",
            "a"
        } }, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(patient, "/screening/results", answers, "no-consent")).StatusCode);
        await Read<Consent>(await Post(patient, "/me/consents", new
            {
                purpose = "HealthScreening",
                policyVersion = "test-v1",
                granted = true
            }));
        var result = await Read<ScreeningResult>(await Post(patient, "/screening/results", answers, "screen1"));
        var next = await Read<ScreeningDefinition>(await Post(author, "/admin/screening/definitions", Definition(2)));
        await Read<ScreeningDefinition>(await Post(reviewer, $"/admin/screening/definitions/{next.Id}/publish", new { version = next.Version }));
        Assert.False((await f.GetAsync<ScreeningDefinition>(first.Id)).Published);
        Assert.Equal(1, (await f.GetAsync<ScreeningResult>(result.Id)).Revision);
        Assert.Contains("Test only advice 1", (await f.GetAsync<ScreeningResult>(result.Id)).AdviceSnapshot);
    }

    [Fact]
    public async Task Rule_test_case_failure_prevents_creating_rule_definition()
    {
        var author = await f.ClientAsync(await f.UserAsync(Roles.Doctor));
        var invalid = Definition(1) with
        {
            TestCases = [new(new() { {
                "q1",
                "a"
            } }, "DifferentResult")]
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(author, "/admin/screening/definitions", invalid)).StatusCode);
    }
}
