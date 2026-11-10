using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bbone.Application;
using Bbone.Domain;
namespace Bbone.Tests;

public sealed class OperationsCompletionTests : IAsyncLifetime
{
    readonly ApiFixture fixture = new();
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }
    static async Task<T> Read<T>(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode} {text}");
        return JsonSerializer.Deserialize<T>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
    [Fact]
    public async Task Runtime_policy_exposes_concurrency_version_and_rejects_stale_updates()
    {
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        await Read<BusinessSetting>(await admin.PutAsJsonAsync("/api/v1/admin/runtime-policy", new PolicyInput(5, 15, 24, 30000, "Initial", null)));
        var current = await Read<JsonElement>(await admin.GetAsync("/api/v1/admin/runtime-policy"));
        var version = current.GetProperty("concurrencyVersion").GetGuid();
        var input = new PolicyInput(10, 20, 12, 40000, "Update", version);
        await Read<BusinessSetting>(await admin.PutAsJsonAsync("/api/v1/admin/runtime-policy", input));
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/v1/admin/runtime-policy", input)).StatusCode);
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/v1/admin/runtime-policy")).StatusCode);
    }
    [Fact]
    public async Task Revision_inbox_is_private_to_authors_and_reviewers_can_read_before_rejecting()
    {
        var editor = await fixture.ClientAsync(await fixture.UserAsync(Roles.Editor));
        var otherEditor = await fixture.ClientAsync(await fixture.UserAsync(Roles.Editor));
        var reviewer = await fixture.ClientAsync(await fixture.UserAsync(Roles.Reviewer));
        var article = await Read<Article>(await editor.PostAsJsonAsync("/api/v1/admin/articles", new ArticleInput("Resources", "resources-" + Guid.NewGuid().ToString("N"), "Resources", "Reading resources", false, null)));
        var revision = await Read<ArticleRevision>(await editor.PostAsJsonAsync($"/api/v1/admin/articles/{article.Id}/revisions", new RevisionInput(article.Version, "Revised title", "Updated resources", [])));
        var own = await Read<JsonElement>(await editor.GetAsync("/api/v1/admin/article-revisions?status=Draft"));
        Assert.Equal(1, own.GetProperty("total").GetInt32());
        var others = await Read<JsonElement>(await otherEditor.GetAsync("/api/v1/admin/article-revisions?status=Draft"));
        Assert.Equal(0, others.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await otherEditor.GetAsync($"/api/v1/admin/article-revisions/{revision.Id}")).StatusCode);
        var detail = await Read<JsonElement>(await reviewer.GetAsync($"/api/v1/admin/article-revisions/{revision.Id}"));
        Assert.Equal("Updated resources", detail.GetProperty("revision").GetProperty("content").GetString());
        var rejected = await Read<ArticleRevision>(await reviewer.PostAsJsonAsync($"/api/v1/admin/article-revisions/{revision.Id}/reject", new RejectRevisionRequest(revision.Version, "Need complete references")));
        Assert.Equal("Rejected", rejected.Status);
        Assert.False((await fixture.GetAsync<Article>(article.Id)).Published);
        Assert.Equal(HttpStatusCode.Conflict, (await reviewer.PostAsJsonAsync($"/api/v1/admin/article-revisions/{revision.Id}/approve", new ApproveRevisionRequest(rejected.Version, null))).StatusCode);
    }
    [Fact]
    public async Task Reviewer_cannot_approve_medical_content_and_doctor_cannot_review_own_revision()
    {
        var doctorUser = await fixture.UserAsync(Roles.Doctor);
        var doctor = await fixture.ClientAsync(doctorUser);
        var reviewer = await fixture.ClientAsync(await fixture.UserAsync(Roles.Reviewer));
        var article = await Read<Article>(await doctor.PostAsJsonAsync("/api/v1/admin/articles", new ArticleInput("Clinical draft", "clinical-" + Guid.NewGuid().ToString("N"), "Care", "Draft for review", true, null)));
        var revision = await Read<ArticleRevision>(await doctor.PostAsJsonAsync($"/api/v1/admin/articles/{article.Id}/revisions", new RevisionInput(article.Version, article.Title, article.Content, [])));
        var body = new ApproveRevisionRequest(revision.Version, null);
        Assert.Equal(HttpStatusCode.Forbidden, (await reviewer.PostAsJsonAsync($"/api/v1/admin/article-revisions/{revision.Id}/approve", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await doctor.PostAsJsonAsync($"/api/v1/admin/article-revisions/{revision.Id}/approve", body)).StatusCode);
    }
}
