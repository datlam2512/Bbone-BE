using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bbone.Tests;

public sealed class IntegrationTests : IAsyncLifetime
{
    readonly ApiFixture f = new();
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

    static async Task<T> Read<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }

    static Task<HttpResponseMessage> Post(HttpClient c, string url, object body, string? key = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body, options: Json)
        };
        if (key != null)
        {
            req.Headers.Add("Idempotency-Key", key);
        }

        return c.SendAsync(req);
    }

    async Task<Order> Order(HttpClient customer, int stock = 10)
    {
        var p = await f.ProductAsync(stock);
        await Read<CartItem>(await customer.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            }));
        var order = await Read<Order>(await Post(
            customer,
            "/api/v1/orders",
            new CheckoutRequest("Customer", "0900000000", "Ho Chi Minh City", "COD", null, 130000),
            Guid.NewGuid().ToString()
        ));
        var seller = await f.ClientAsync(await f.UserAsync(Roles.Commerce));
        return await Read<Order>(await Post(seller, $"/api/v1/admin/orders/{order.Id}/confirm", new { order.Version }));
    }

    [Fact]
    public async Task Health_and_openapi_are_available()
    {
        var c = f.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/health/ready")).StatusCode);
        var r = await c.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("/api/v1/admin/shipments", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Anonymous_cannot_access_admin()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.CreateClient().GetAsync("/api/v1/admin/shipments")).StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_access_admin()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/admin/users")).StatusCode);
    }

    [Fact]
    public async Task Login_refresh_and_logout_revoke_sessions()
    {
        var u = await f.UserAsync();
        var c = f.CreateClient();
        var pair = await Read<TokenPair>(await Post(c, "/api/v1/auth/login", new LoginRequest(u.Email, "Test-password-123456!")));
        var fresh = await Read<TokenPair>(await Post(c, "/api/v1/auth/refresh", new TokenRequestForTest(pair.RefreshToken)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(c, "/api/v1/auth/refresh", new TokenRequestForTest(pair.RefreshToken))).StatusCode);
        c.DefaultRequestHeaders.Authorization = new("Bearer", fresh.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(c, "/api/v1/auth/logout?all=true", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/v1/me/")).StatusCode);
    }

    sealed record TokenRequestForTest(string Token);

    [Fact]
    public async Task Unverified_account_cannot_login()
    {
        var u = await f.UserAsync(verified: false);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await Post(f.CreateClient(), "/api/v1/auth/login", new LoginRequest(u.Email, "Test-password-123456!"))).StatusCode
        );
    }

    [Fact]
    public async Task Order_is_idempotent_and_snapshots_price()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var p = await f.ProductAsync(2);
        await Read<CartItem>(await c.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            }));
        var request = new CheckoutRequest("Recipient", "0900000000", "Delivery Address", "COD", null, 130000);
        var o = await Read<Order>(await Post(c, "/api/v1/orders", request, "same-checkout"));
        var duplicate = await Read<Order>(await Post(c, "/api/v1/orders", request, "same-checkout"));
        Assert.Equal(o.Id, duplicate.Id);
        Assert.Equal(o.Version, duplicate.Version);
        Assert.Equal(1, (await f.GetAsync<Product>(p.Id)).Reserved);
        await f.SetAsync<Product>(p.Id, x => x.Price = 200000);
        Assert.Equal(130000, (await f.GetAsync<Order>(o.Id)).Total);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(c, "/api/v1/orders", request with { Recipient = "Different" }, "same-checkout")).StatusCode);
    }

    [Fact]
    public async Task Checkout_rejects_client_price_tampering()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var p = await f.ProductAsync();
        await c.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            });
        var r = await Post(c, "/api/v1/orders", new CheckoutRequest("N", "0900000000", "A", "COD", null, 1), "tampered");
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(0, (await f.GetAsync<Product>(p.Id)).Reserved);
    }

    [Fact]
    public async Task Two_customers_cannot_consume_last_stock()
    {
        var p = await f.ProductAsync(1);
        var c1 = await f.ClientAsync(await f.UserAsync());
        var c2 = await f.ClientAsync(await f.UserAsync());
        await c1.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            });
        await c2.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            });
        var r = new CheckoutRequest("N", "0900000000", "A", "COD", null, 130000);
        var responses = await Task.WhenAll(Post(c1, "/api/v1/orders", r, "stock1"), Post(c2, "/api/v1/orders", r, "stock2"));
        Assert.Single(responses, x => x.IsSuccessStatusCode);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, (await f.GetAsync<Product>(p.Id)).Reserved);
    }

    [Fact]
    public async Task Booking_hold_is_atomic_and_repeat_confirmation_is_safe()
    {
        var slot = await f.SlotAsync();
        var c = await f.ClientAsync(await f.UserAsync());
        var other = await f.ClientAsync(await f.UserAsync());
        var h = await Read<BookingHold>(await Post(c, "/api/v1/appointments/holds/" + slot.Id, new { }, "hold"));
        Assert.Equal(HttpStatusCode.Conflict, (await Post(other, "/api/v1/appointments/holds/" + slot.Id, new { }, "hold2")).StatusCode);
        var r = new ConfirmBooking(h.Id, "Patient", "0900000000", "", 300000);
        var a = await Read<Appointment>(await Post(c, "/api/v1/appointments/", r, "confirm"));
        var again = await Read<Appointment>(await Post(c, "/api/v1/appointments/", r, "confirm"));
        Assert.Equal(a.Id, again.Id);
        Assert.Equal(1, (await f.GetAsync<Slot>(slot.Id)).Reserved);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/api/v1/appointments/" + a.Id)).StatusCode);
    }

    [Fact]
    public async Task Expired_hold_cannot_confirm()
    {
        var slot = await f.SlotAsync();
        var c = await f.ClientAsync(await f.UserAsync());
        var h = await Read<BookingHold>(await Post(c, "/api/v1/appointments/holds/" + slot.Id, new { }, "hold"));
        await f.SetAsync<BookingHold>(h.Id, x => x.ExpiresAt = DateTime.UtcNow.AddMinutes(-1));
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await Post(c, "/api/v1/appointments/", new ConfirmBooking(h.Id, "N", "0900000000", "", 300000), "confirm")).StatusCode
        );
    }

    [Fact]
    public async Task Ownership_is_checked_for_order_and_shipment()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var other = await f.ClientAsync(await f.UserAsync());
        var o = await Order(c);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/api/v1/orders/" + o.Id)).StatusCode);
        var admin = await f.ClientAsync(await f.UserAsync(Roles.Admin));
        var sh = await Read<Shipment>(await Post(admin, "/api/v1/admin/shipments", new ShipmentInput(o.Id, "Manual", "TRK-" + Guid.NewGuid(), null, null), "shipment"));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/api/v1/shipments/" + sh.Id)).StatusCode);
    }

    [Fact]
    public async Task Delivery_lifecycle_preserves_cod_and_stock_invariants()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var o = await Order(c);
        var admin = await f.ClientAsync(await f.UserAsync(Roles.Admin));
        var s = await Read<Shipment>(await Post(
            admin,
            "/api/v1/admin/shipments",
            new ShipmentInput(o.Id, "Manual", "TRK-" + Guid.NewGuid(), DateTime.UtcNow.AddDays(1), null),
            "shipment"
        ));
        async Task Move(ShipmentStatus state, string reason = "", string evidence = "")
        {
            s = await Read<Shipment>(await Post(
                admin,
                $"/api/v1/admin/shipments/{s.Id}/status",
                new DeliveryChange(s.Version, state, reason, evidence, DateTime.UtcNow, null),
                Guid.NewGuid().ToString()
            ));
        }

        await Move(ShipmentStatus.Ready);
        await Move(ShipmentStatus.HandedOver);
        await Move(ShipmentStatus.InTransit);
        await Move(ShipmentStatus.OutForDelivery);
        await Move(ShipmentStatus.DeliveryFailed, "Absent");
        await Move(ShipmentStatus.OutForDelivery);
        await Move(ShipmentStatus.Delivered, "", "POD-001");
        Assert.Equal(2, s.Attempts);
        var actual = await f.GetAsync<Order>(o.Id);
        Assert.Equal(OrderStatus.Delivered, actual.Status);
        Assert.Equal(PaymentStatus.Unpaid, actual.PaymentStatus);
        Assert.True(actual.InventoryCommitted);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await Post(
                admin,
                $"/api/v1/admin/shipments/{s.Id}/status",
                new DeliveryChange(s.Version, ShipmentStatus.Cancelled, "Cancelled", "", DateTime.UtcNow, null),
                "invalid"
            )).StatusCode
        );
    }

    [Fact]
    public async Task Stale_shipment_version_is_rejected()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var o = await Order(c);
        var a = await f.ClientAsync(await f.UserAsync(Roles.Admin));
        var s = await Read<Shipment>(await Post(a, "/api/v1/admin/shipments", new ShipmentInput(o.Id, "Manual", Guid.NewGuid().ToString(), null, null), "ship"));
        await Read<Shipment>(await Post(a, $"/api/v1/admin/shipments/{s.Id}/status", new DeliveryChange(s.Version, ShipmentStatus.Ready, "", "", DateTime.UtcNow, null), "ready"));
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await Post(a, $"/api/v1/admin/shipments/{s.Id}/status", new DeliveryChange(s.Version, ShipmentStatus.Ready, "", "", DateTime.UtcNow, null), "stale")).StatusCode
        );
    }

    [Fact]
    public async Task Disabled_payment_provider_is_not_reported_as_success()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var p = await f.ProductAsync();
        await c.PutAsJsonAsync("/api/v1/cart/items", new
            {
                productId = p.Id,
                quantity = 1
            });
        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            (await Post(c, "/api/v1/orders", new CheckoutRequest("N", "0900000000", "A", "Online", null, 130000), "online")).StatusCode
        );
    }

    [Fact]
    public async Task Medical_data_is_not_accessible_to_admin()
    {
        var admin = await f.ClientAsync(await f.UserAsync(Roles.Admin));
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/v1/staff/encounters")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await f.CreateClient().GetAsync("/api/v1/screening/definitions/knee")).StatusCode);
    }

    [Fact]
    public async Task Revoking_user_blocks_existing_jwt()
    {
        var u = await f.UserAsync();
        var c = await f.ClientAsync(u);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/me/")).StatusCode);
        await f.SetAsync<User>(u.Id, x => x.Active = false);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/v1/me/")).StatusCode);
    }

    [Fact]
    public async Task Webhook_requires_signature()
    {
        var c = f.CreateClient();
        var body = new CarrierEvent("test", Guid.NewGuid(), ShipmentStatus.InTransit, "", "", DateTime.UtcNow);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(c, "/api/v1/webhooks/carrier", body)).StatusCode);
    }

    [Fact]
    public async Task Signed_duplicate_carrier_events_do_not_duplicate_timeline()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var o = await Order(c);
        var a = await f.ClientAsync(await f.UserAsync(Roles.Admin));
        var s = await Read<Shipment>(await Post(a, "/api/v1/admin/shipments", new ShipmentInput(o.Id, "Manual", Guid.NewGuid().ToString(), null, null), "ship"));
        var payload = JsonSerializer.Serialize(new CarrierEvent("carrier-event-001", s.Id, ShipmentStatus.Ready, "", "", DateTime.UtcNow), Json);
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var sign = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(ApiFixture.WebhookSecret), Encoding.UTF8.GetBytes(timestamp + "\n" + payload)));
        async Task<HttpResponseMessage> Send()
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/carrier")
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
            req.Headers.Add("X-Webhook-Timestamp", timestamp);
            req.Headers.Add("X-Webhook-Signature", sign);
            return await f.CreateClient().SendAsync(req);
        }

        await Read<Shipment>(await Send());
        await Read<Shipment>(await Send());
        using var scope = f.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<BboneDbContext>().ShipmentEvents.CountAsync(x => x.ShipmentId == s.Id));
    }

    [Fact]
    public async Task Refund_reservations_cannot_exceed_collected_amount()
    {
        var user = await f.UserAsync();
        var client = await f.ClientAsync(user);
        var o = await Order(client);
        Guid paymentId;
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var payment = new Payment
            {
                OrderId = o.Id,
                Amount = o.Total,
                Status = PaymentStatus.Paid,
                Provider = "Test",
                ProviderReference = Guid.NewGuid().ToString()
            };
            db.Payments.Add(payment);
            await db.SaveChangesAsync();
            paymentId = payment.Id;
        }

        await f.SetAsync<Order>(o.Id, x => x.Status = OrderStatus.Cancelled);
        var responses = await Task.WhenAll(
            Post(client, "/api/v1/refunds", new
                {
                    paymentId,
                    amount = 80000,
                    reason = "Return item"
                }, "refund1"),
            Post(client, "/api/v1/refunds", new
                {
                    paymentId,
                    amount = 80000,
                    reason = "Return item"
                }, "refund2")
        );
        Assert.Single(responses, x => x.IsSuccessStatusCode);
        Assert.Single(responses, x => x.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Late_payment_is_reconciled_without_confirming_expired_order()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var o = await Order(c);
        await f.SetAsync<Order>(
            o.Id,
            x =>
            {
                x.Status = OrderStatus.Cancelled;
                x.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
                x.InventoryReleased = true;
            }
        );
        Payment p;
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            p = new Payment
            {
                OrderId = o.Id,
                Amount = o.Total,
                Provider = "Test",
                ProviderReference = "late-pay"
            };
            db.Payments.Add(p);
            await db.SaveChangesAsync();
        }

        await Read<Payment>(await Signed("payments", new PaymentWebhook("late-pay-event", p.Id, p.ProviderReference, p.Amount, "VND", "Paid")));
        var actual = await f.GetAsync<Order>(o.Id);
        Assert.Equal(OrderStatus.Cancelled, actual.Status);
        Assert.Equal(PaymentStatus.Paid, actual.PaymentStatus);
        using var check = f.Services.CreateScope();
        Assert.True(await check.ServiceProvider.GetRequiredService<BboneDbContext>().OutboxMessages.AnyAsync(x => x.Kind == "Reconciliation" && x.Status == "NeedsReview"));
    }

    async Task<HttpResponseMessage> Signed(string endpoint, object payload)
    {
        var raw = JsonSerializer.Serialize(payload, Json);
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(ApiFixture.WebhookSecret), Encoding.UTF8.GetBytes(timestamp + "\n" + raw)));
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/" + endpoint)
        {
            Content = new StringContent(raw, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Webhook-Timestamp", timestamp);
        request.Headers.Add("X-Webhook-Signature", signature);
        return await f.CreateClient().SendAsync(request);
    }

    [Fact]
    public async Task Successful_refund_callback_is_idempotent_and_updates_balance()
    {
        var u = await f.UserAsync();
        var c = await f.ClientAsync(u);
        var o = await Order(c);
        Refund r;
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var p = new Payment
            {
                OrderId = o.Id,
                Amount = o.Total,
                Status = PaymentStatus.Paid,
                Provider = "Test",
                ProviderReference = "paid-refund"
            };
            db.Payments.Add(p);
            r = new Refund
            {
                PaymentId = p.Id,
                RequestedBy = u.Id,
                Amount = 30000,
                Status = RefundStatus.Processing,
                ProviderReference = "refund-ref"
            };
            db.Refunds.Add(r);
            await db.SaveChangesAsync();
        }

        var payload = new RefundWebhook("refund-event", r.Id, r.ProviderReference, r.Amount, "Succeeded");
        await Read<Refund>(await Signed("refunds", payload));
        await Read<Refund>(await Signed("refunds", payload));
        Assert.Equal(RefundStatus.Succeeded, (await f.GetAsync<Refund>(r.Id)).Status);
        Assert.Equal(PaymentStatus.PartiallyRefunded, (await f.GetAsync<Order>(o.Id)).PaymentStatus);
    }

    [Fact]
    public async Task Anonymous_cart_merge_does_not_double_add_on_retry()
    {
        var c = await f.ClientAsync(await f.UserAsync());
        var p = await f.ProductAsync();
        var payload = new[]
        {
            new CartMergeItem(p.Id, 2)
        };
        await Read<JsonElement>(await Post(c, "/api/v1/cart/merge", payload, "merge-1"));
        await Read<JsonElement>(await Post(c, "/api/v1/cart/merge", payload, "merge-1"));
        var cart = await Read<JsonElement>(await c.GetAsync("/api/v1/cart/"));
        Assert.Equal(2, cart[0].GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task Booking_price_change_requires_customer_acceptance()
    {
        var slot = await f.SlotAsync();
        var c = await f.ClientAsync(await f.UserAsync());
        var h = await Read<BookingHold>(await Post(c, "/api/v1/appointments/holds/" + slot.Id, new { }, "hold-price"));
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await Post(c, "/api/v1/appointments/", new ConfirmBooking(h.Id, "N", "0900000000", "", 1), "wrong-price")).StatusCode
        );
        Assert.False((await f.GetAsync<BookingHold>(h.Id)).Converted);
    }

    [Fact]
    public async Task Registration_tokens_are_hashed_and_outbox_secrets_are_encrypted()
    {
        var email = Guid.NewGuid() + "@example.test";
        Assert.Equal(
            HttpStatusCode.Accepted,
            (await Post(f.CreateClient(), "/api/v1/auth/register", new RegisterRequest(email, "long-password-123456", "N", "0900000000", "terms-v1"))).StatusCode
        );
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var u = await db.Users.SingleAsync(x => x.Email == email);
        var row = await db.IdentityTokens.SingleAsync(x => x.UserId == u.Id);
        var job = await db.OutboxMessages.SingleAsync(x => x.Kind == "Identity");
        Assert.DoesNotContain("token", job.Payload, StringComparison.OrdinalIgnoreCase);
        using var payload = JsonDocument.Parse(scope.ServiceProvider.GetRequiredService<ISecretCipher>().Unprotect(job.Payload));
        var token = payload.RootElement.GetProperty("token").GetString()!;
        Assert.NotEqual(token, row.TokenHash);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(f.CreateClient(), "/api/v1/auth/verify", new { token })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(f.CreateClient(), "/api/v1/auth/verify", new { token })).StatusCode);
    }

    [Fact]
    public async Task Role_context_switch_limits_privileges_and_revokes_previous_session()
    {
        var u = await f.UserAsync();
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            db.UserRoles.Add(new UserRole
                {
                    UserId = u.Id,
                    Role = Roles.Commerce
                });
            await db.SaveChangesAsync();
        }

        var c = await f.ClientAsync(u);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/admin/shipments")).StatusCode);
        var pair = await Read<TokenPair>(await Post(c, "/api/v1/auth/role-context", new { role = Roles.Commerce }));
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/v1/me/")).StatusCode);
        c.DefaultRequestHeaders.Authorization = new("Bearer", pair.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/admin/shipments")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/staff/encounters")).StatusCode);
    }

    [Fact]
    public async Task Report_export_requires_explicit_permission()
    {
        var u = await f.UserAsync(Roles.Admin);
        var c = await f.ClientAsync(u);
        var slot = await f.SlotAsync();
        var url = $"/api/v1/admin/reports/appointments.csv?clinicId={slot.ClinicId}&from={DateTime.UtcNow.AddDays(-1):O}&to={DateTime.UtcNow.AddDays(1):O}";
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(url)).StatusCode);
        await f.SetAsync<User>(u.Id, x => x.CanExport = true);
        var response = await c.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Missing_required_fields_return_validation_error()
    {
        var r = await Post(
            f.CreateClient(),
            "/api/v1/auth/register",
            new
            {
                email = "test@example.test",
                password = (string?)null,
                name = "Test",
                phone = "0900000000",
                termsVersion = "v1"
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
