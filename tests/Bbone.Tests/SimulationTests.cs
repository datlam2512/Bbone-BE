using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;

namespace Bbone.Tests;

public sealed class SimulationTests : IAsyncLifetime
{
    readonly ApiFixture f = new(simulation: true);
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
        var text = await request.Content.ReadAsStringAsync();
        Assert.True(request.IsSuccessStatusCode, $"{request.StatusCode} {text}");
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }

    static Task<HttpResponseMessage> Post(HttpClient c, string path, object body, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1" + path)
        {
            Content = JsonContent.Create(body, options: Json)
        };
        request.Headers.Add("Idempotency-Key", key);
        return c.SendAsync(request);
    }

    [Fact]
    public async Task Vietqr_simulation_has_inert_qr_and_idempotent_settlement()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var p = await f.ProductAsync();
        await c.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            });
        var order = await Read<Order>(await Post(c, "/orders/", new CheckoutRequest("N", "0900000000", "Address", "VietQR", null, 130000), "sim-order"));
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        var pay = await Read<Payment>(await Post(c, $"/orders/{order.Id}/payments", new { }, "sim-payment"));
        Assert.True(pay.IsSimulation);
        Assert.Equal(PaymentStatus.Pending, pay.Status);
        var qr = await c.GetAsync(pay.CheckoutUrl);
        Assert.Equal(HttpStatusCode.OK, qr.StatusCode);
        var svg = await qr.Content.ReadAsStringAsync();
        Assert.Contains("KHONG CHUYEN TIEN", svg);
        Assert.DoesNotContain("img.vietqr.io", svg);
        await Read<Payment>(await Post(c, $"/simulation/payments/{pay.Id}/settle", new { success = true }, "settle"));
        await Read<Payment>(await Post(c, $"/simulation/payments/{pay.Id}/settle", new { success = true }, "settle"));
        var result = await f.GetAsync<Order>(order.Id);
        Assert.Equal(PaymentStatus.Paid, result.PaymentStatus);
        Assert.Equal(OrderStatus.PendingConfirmation, result.Status);
    }

    [Fact]
    public async Task Simulation_cannot_settle_another_customers_payment()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var other = await f.ClientAsync(await f.UserAsync());
        var p = await f.ProductAsync();
        await c.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            });
        var order = await Read<Order>(await Post(c, "/orders/", new CheckoutRequest("N", "0900000000", "A", "VietQR", null, 130000), "order"));
        var pay = await Read<Payment>(await Post(c, $"/orders/{order.Id}/payments", new { }, "payment"));
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, $"/simulation/payments/{pay.Id}/settle", new { success = true }, "settle")).StatusCode);
        Assert.Equal(PaymentStatus.Pending, (await f.GetAsync<Payment>(pay.Id)).Status);
    }
}
