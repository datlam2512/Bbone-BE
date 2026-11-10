using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Persistence;
using Bbone.Infrastructure.Integrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace Bbone.Tests;

public sealed class ManualQrPaymentTests : IAsyncLifetime
{
    readonly ApiFixture fixture = new(manualPayments: true);
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }
    static async Task<T> Read<T>(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }
    static Task<HttpResponseMessage> Post(HttpClient client, string path, object body, string? key = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1" + path) { Content = JsonContent.Create(body, options: Json) };
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString("N"));
        return client.SendAsync(request);
    }
    async Task<(HttpClient Customer, HttpClient Finance, HttpClient Seller, Order Order, Payment Payment)> Purchase(bool paid = false)
    {
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        var finance = await fixture.ClientAsync(await fixture.UserAsync(Roles.Finance));
        var seller = await fixture.ClientAsync(await fixture.UserAsync(Roles.Commerce));
        var product = await fixture.ProductAsync();
        await customer.PutAsJsonAsync("/api/v1/cart/items", new { productId = product.Id, quantity = 1 });
        var order = await Read<Order>(await Post(customer, "/orders", new CheckoutRequest("Test", "0900000000", "Test address", "VietQR", null, 130000)));
        var payment = await Read<Payment>(await Post(customer, $"/orders/{order.Id}/payments", new { }));
        order = await fixture.GetAsync<Order>(order.Id);
        if (paid)
        {
            payment = await Read<Payment>(await Post(finance, $"/admin/payments/{payment.Id}/bank-receipt", new ConfirmBankPayment(payment.Version, payment.Amount, "TEST-BANK-" + payment.Id, DateTime.UtcNow)));
            order = await fixture.GetAsync<Order>(order.Id);
        }
        return (customer, finance, seller, order, payment);
    }
    [Fact]
    public async Task Real_qr_does_not_allow_customer_to_assert_paid_and_receipt_is_queued_once()
    {
        var p = await Purchase();
        Assert.False(p.Payment.IsSimulation);
        Assert.Equal("VietQrManual", p.Payment.Provider);
        Assert.StartsWith("https://img.vietqr.io/image/VCB-TEST12345-", p.Payment.CheckoutUrl);
        var receipt = new ConfirmBankPayment(p.Payment.Version, p.Payment.Amount, "BANK-TEST-001", DateTime.UtcNow);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(p.Customer, $"/admin/payments/{p.Payment.Id}/bank-receipt", receipt)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(p.Finance, $"/admin/payments/{p.Payment.Id}/bank-receipt", receipt with { Amount = 1 })).StatusCode);
        await Read<Payment>(await Post(p.Finance, $"/admin/payments/{p.Payment.Id}/bank-receipt", receipt, "receipt"));
        await Read<Payment>(await Post(p.Finance, $"/admin/payments/{p.Payment.Id}/bank-receipt", receipt, "receipt"));
        Assert.Equal(OrderStatus.PendingConfirmation, (await fixture.GetAsync<Order>(p.Order.Id)).Status);
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var job = Assert.Single(await db.OutboxMessages.Where(x => x.Kind == "PaymentReceipt").ToListAsync());
        var mail = await PaymentReceiptContent.CreateAsync(db, job, "https://bbone.example", default);
        Assert.Contains(p.Order.Code, mail.Subject);
        Assert.Contains("130.000", mail.Text);
        Assert.DoesNotContain("[MÔ PHỎNG]", mail.Subject);
        var detail = await Read<JsonElement>(await p.Customer.GetAsync($"/api/v1/orders/{p.Order.Id}"));
        Assert.Equal("Pending", detail.GetProperty("payments")[0].GetProperty("receiptEmailStatus").GetString());
    }
    [Fact]
    public async Task Seller_confirmation_prevents_cancellation_even_when_paid()
    {
        var p = await Purchase(paid: true);
        var confirmed = await Read<Order>(await Post(p.Seller, $"/admin/orders/{p.Order.Id}/confirm", new { p.Order.Version }));
        Assert.Equal(OrderStatus.Confirmed, confirmed.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(p.Customer, "/refunds", new { paymentId = p.Payment.Id, amount = p.Payment.Amount, reason = "Bypass confirmed order" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(p.Customer, $"/orders/{p.Order.Id}/cancel", new { confirmed.Version, reason = "Cancel" })).StatusCode);
    }
    [Fact]
    public async Task Paid_cancellation_requires_refund_destination_and_manual_evidence_without_fake_transfer()
    {
        var p = await Purchase(paid: true);
        var pending = await Read<Order>(await Post(p.Customer, $"/orders/{p.Order.Id}/cancel", new { p.Order.Version, reason = "Not needed" }));
        Assert.True(pending.CancellationPending);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(p.Seller, $"/admin/orders/{p.Order.Id}/confirm", new { pending.Version })).StatusCode);
        await Read<Order>(await Post(p.Seller, $"/admin/orders/{p.Order.Id}/cancellation-decision", new CancellationDecision(pending.Version, true, "Accepted")));
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var refund = await db.Refunds.AsNoTracking().SingleAsync(x => x.PaymentId == p.Payment.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(p.Finance, $"/admin/refunds/{refund.Id}/bank-evidence", new ManualRefundInput(refund.Version, "FAKE-PRESTART"))).StatusCode);
        var destination = new RefundDestinationInput(refund.Version, "VCB", "TEST-ACCOUNT", "Test User");
        // Invalid account format cannot reach the finance workflow.
        Assert.Equal(HttpStatusCode.BadRequest, (await p.Customer.PutAsJsonAsync($"/api/v1/refunds/{refund.Id}/destination", destination)).StatusCode);
        destination = destination with { AccountNumber = "1234567890" };
        refund = await Read<Refund>(await p.Customer.PutAsJsonAsync($"/api/v1/refunds/{refund.Id}/destination", destination));
        var stored = await fixture.GetAsync<Refund>(refund.Id);
        Assert.NotEmpty(stored.DestinationEncrypted);
        Assert.DoesNotContain("1234567890", stored.DestinationEncrypted);
        var locked = await Read<Refund>(await Post(p.Finance, $"/admin/refunds/{refund.Id}/manual-start", new { refund.Version }));
        Assert.Equal(RefundStatus.Processing, locked.Status);
        Assert.Equal(PaymentStatus.Paid, (await fixture.GetAsync<Payment>(p.Payment.Id)).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await p.Customer.PutAsJsonAsync($"/api/v1/refunds/{refund.Id}/destination", destination with { Version = locked.Version })).StatusCode);
        var completed = await Read<Refund>(await Post(p.Finance, $"/admin/refunds/{refund.Id}/bank-evidence", new ManualRefundInput(locked.Version, "TEST-REAL-WORLD-EVIDENCE"), "refund-evidence"));
        Assert.Equal(RefundStatus.Succeeded, completed.Status);
        Assert.Equal(PaymentStatus.Refunded, (await fixture.GetAsync<Payment>(p.Payment.Id)).Status);
        Assert.Equal(PaymentStatus.Refunded, (await fixture.GetAsync<Order>(p.Order.Id)).PaymentStatus);
    }
    [Fact]
    public async Task Late_receipt_for_cancelled_unpaid_order_creates_refund_instead_of_reopening()
    {
        var p = await Purchase();
        await Read<Order>(await Post(p.Customer, $"/orders/{p.Order.Id}/cancel", new { p.Order.Version, reason = "Cancelled before pay" }));
        await Read<Payment>(await Post(p.Finance, $"/admin/payments/{p.Payment.Id}/bank-receipt", new ConfirmBankPayment(p.Payment.Version, p.Payment.Amount, "LATE-RECEIPT", DateTime.UtcNow)));
        Assert.Equal(OrderStatus.Cancelled, (await fixture.GetAsync<Order>(p.Order.Id)).Status);
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        Assert.Equal(p.Payment.Amount, (await db.Refunds.SingleAsync(x => x.PaymentId == p.Payment.Id)).Amount);
    }
}
