using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;

namespace Bbone.Tests;

public sealed class SymptomAndCancellationTests : IAsyncLifetime
{
    readonly ApiFixture fixture = new(simulation: true);
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }
    static async Task<T> Read<T>(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode} {text}");
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }
    static Task<HttpResponseMessage> Post(HttpClient client, string path, object body, string? key = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1" + path) { Content = JsonContent.Create(body, options: Json) };
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString("N"));
        return client.SendAsync(request);
    }
    static SymptomCheckInput Input(string region = "knee")
    {
        var definition = SymptomCheckService.Definition(region);
        return new(region, definition.Revision, definition.Questions.ToDictionary(q => q.Id,
            q => q.Id == "adult" ? "Có" : q.Id == "duration" ? "Mới xuất hiện" : "Không"), true);
    }

    [Theory]
    [InlineData("knee", "locking", "Urgent")]
    [InlineData("spine", "neurology", "Emergency")]
    [InlineData("elbow", "injury", "Emergency")]
    [InlineData("hip", "hot", "Urgent")]
    [InlineData("wrist", "impact", "Appointment")]
    [InlineData("shoulder", "arm", "Urgent")]
    public void Published_warning_guidance_overrides_other_answers(string region, string question, string outcome)
    {
        var input = Input(region); input.Answers[question] = "Có";
        var result = SymptomCheckService.Evaluate(input, DateTime.UtcNow);
        Assert.Equal(outcome, result.Outcome);
        Assert.NotEmpty(result.Sources);
        Assert.DoesNotContain("viêm khớp", result.Advice.ToLowerInvariant());
        var guidance = SymptomResultGuidance.From(result, SymptomCheckService.Definition(region));
        Assert.NotEmpty(guidance.Observations);
        Assert.NotEmpty(guidance.NextSteps);
        if (outcome is "Emergency" or "Urgent")
            Assert.DoesNotContain(guidance.Observations, item => item.Title == "Thời gian và diễn tiến");
    }
    [Fact]
    public void Walking_weight_bearing_question_only_applies_to_lower_limb_regions()
    {
        foreach (var region in new[] { "shoulder", "elbow", "wrist", "spine" })
            Assert.DoesNotContain(SymptomCheckService.Definition(region).Questions, x => x.Id == "weight");
        foreach (var region in new[] { "knee", "hip", "ankle" })
            Assert.Contains(SymptomCheckService.Definition(region).Questions, x => x.Id == "weight");
    }
    [Fact]
    public void Missing_unknown_invalid_answers_and_stale_revision_are_rejected()
    {
        var input = Input(); input.Answers.Remove("hot");
        Assert.Throws<BusinessException>(() => SymptomCheckService.Evaluate(input, DateTime.UtcNow));
        input = Input(); input.Answers["unknown"] = "Có";
        Assert.Throws<BusinessException>(() => SymptomCheckService.Evaluate(input, DateTime.UtcNow));
        input = Input(); input.Answers["hot"] = "maybe";
        Assert.Throws<BusinessException>(() => SymptomCheckService.Evaluate(input, DateTime.UtcNow));
        Assert.Throws<BusinessException>(() => SymptomCheckService.Evaluate(Input() with { Revision = "old" }, DateTime.UtcNow));
        Assert.Throws<BusinessException>(() => SymptomCheckService.Evaluate(Input() with { Consent = false }, DateTime.UtcNow));
    }
    [Fact]
    public void No_warning_does_not_claim_no_disease_and_unknown_prompts_clinician()
    {
        Assert.Equal("Information", SymptomCheckService.Evaluate(Input(), DateTime.UtcNow).Outcome);
        var input = Input(); input.Answers["hot"] = "Không chắc";
        Assert.Equal("Appointment", SymptomCheckService.Evaluate(input, DateTime.UtcNow).Outcome);
    }
    [Fact]
    public async Task Anonymous_assessment_requires_explicit_save_and_records_are_private()
    {
        var client = fixture.CreateClient();
        var response = await Read<JsonElement>(await Post(client, "/screening/check/assess", Input()));
        Assert.NotEmpty(response.GetProperty("guidance").GetProperty("nextSteps").EnumerateArray());
        var user = await fixture.ClientAsync(await fixture.UserAsync());
        var other = await fixture.ClientAsync(await fixture.UserAsync());
        var history = await Read<JsonElement>(await user.GetAsync("/api/v1/screening/check/results"));
        Assert.Equal(0, history.GetProperty("total").GetInt32());
        var body = new SaveSymptomCheckInput(response.GetProperty("claimToken").GetString()!, true);
        var saved = await Read<SymptomCheckRecord>(await Post(user, "/screening/check/results", body));
        var repeated = await Read<SymptomCheckRecord>(await Post(user, "/screening/check/results", body));
        Assert.Equal(saved.Id, repeated.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(other, "/screening/check/results", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(client, "/screening/check/results", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(user, "/screening/check/results", body with { Consent = false })).StatusCode);
    }
    async Task<(HttpClient Customer, Order Order)> PaidOrder()
    {
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        var product = await fixture.ProductAsync();
        await customer.PutAsJsonAsync("/api/v1/cart/items", new { productId = product.Id, quantity = 1 });
        var order = await Read<Order>(await Post(customer, "/orders/", new CheckoutRequest("Test", "0900000000", "Test address", "VietQR", null, 130000)));
        var payment = await Read<Payment>(await Post(customer, $"/orders/{order.Id}/payments", new { }));
        await Read<Payment>(await Post(customer, $"/simulation/payments/{payment.Id}/settle", new { success = true }));
        return (customer, await fixture.GetAsync<Order>(order.Id));
    }
    [Fact]
    public async Task Paid_cancel_waits_for_seller_blocks_dispatch_and_creates_refund_only_after_approval()
    {
        var (customer, order) = await PaidOrder();
        var seller = await fixture.ClientAsync(await fixture.UserAsync(Roles.Commerce));
        var pending = await Read<Order>(await Post(customer, $"/orders/{order.Id}/cancel", new { version = order.Version, reason = "Không còn nhu cầu" }));
        Assert.True(pending.CancellationPending);
        Assert.Equal(OrderStatus.PendingConfirmation, pending.Status);
        Assert.Equal(PaymentStatus.Paid, pending.PaymentStatus);
        Assert.False(pending.InventoryReleased);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(seller, $"/admin/orders/{order.Id}/process", new { version = pending.Version })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(customer, $"/orders/{order.Id}/cancel", new { version = pending.Version, reason = "Gửi lặp" })).StatusCode);
        var cancelled = await Read<Order>(await Post(seller, $"/admin/orders/{order.Id}/cancellation-decision", new CancellationDecision(pending.Version, true, "Đồng ý hủy")));
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.False(cancelled.CancellationPending);
        Assert.True(cancelled.InventoryReleased);
        Assert.Equal(PaymentStatus.Paid, cancelled.PaymentStatus); // No fake refund success.
        var detail = await Read<JsonElement>(await customer.GetAsync($"/api/v1/orders/{order.Id}"));
        var refunds = detail.GetProperty("refunds");
        Assert.Equal(1, refunds.GetArrayLength());
        Assert.Equal("Requested", refunds[0].GetProperty("status").GetString());
        Assert.Equal(order.Total, refunds[0].GetProperty("amount").GetInt64());
    }
    [Fact]
    public async Task Rejection_retains_paid_order_and_cannot_be_decided_by_customer_or_stale_version()
    {
        var (customer, order) = await PaidOrder();
        var seller = await fixture.ClientAsync(await fixture.UserAsync(Roles.Commerce));
        var pending = await Read<Order>(await Post(customer, $"/orders/{order.Id}/cancel", new { version = order.Version, reason = "Lý do hủy" }));
        var decision = new CancellationDecision(pending.Version, false, "Đã xác nhận tiếp tục đơn với khách");
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(customer, $"/admin/orders/{order.Id}/cancellation-decision", decision)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(seller, $"/admin/orders/{order.Id}/cancellation-decision", decision with { Version = order.Version })).StatusCode);
        var rejected = await Read<Order>(await Post(seller, $"/admin/orders/{order.Id}/cancellation-decision", decision));
        Assert.False(rejected.CancellationPending);
        Assert.Equal(OrderStatus.PendingConfirmation, rejected.Status);
        Assert.Equal(PaymentStatus.Paid, rejected.PaymentStatus);
    }
}
