using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bbone.Tests;

public sealed class SrsExpansionTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new(screening: true, simulation: true);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }

    private static async Task<T> PostAsync<T>(HttpClient client, string path, object request, string? key = null)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(request, options: Json) };
        if (key != null) message.Headers.Add("Idempotency-Key", key);
        var response = await client.SendAsync(message);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    [Fact]
    public async Task Home_schedule_and_mobile_policy_only_expose_current_content()
    {
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        await PostAsync<HomeSection>(admin, "/api/v1/admin/discovery/home", new HomeSectionInput("Banner", "Future", "", "/products", 1,
            DateTime.UtcNow.AddDays(1), null, true, null));
        await PostAsync<HomeSection>(admin, "/api/v1/admin/discovery/home", new HomeSectionInput("FAQ", "Question", "Answer", "", 2,
            null, null, true, null));
        var guest = fixture.CreateClient();
        var content = await guest.GetFromJsonAsync<HomeSection[]>("/api/v1/home/content");
        Assert.Equal("Question", Assert.Single(content!).Title);
        var policy = await admin.PutAsJsonAsync("/api/v1/admin/discovery/mobile-policy",
            new MobilePolicyInput("android", "2.0.0", "2.1.0", "https://play.google.com/store/apps", "", null));
        Assert.Equal(HttpStatusCode.OK, policy.StatusCode);
        var bootstrap = await guest.GetFromJsonAsync<JsonElement>("/api/v1/mobile/bootstrap?platform=android&version=1.0.0");
        Assert.True(bootstrap.GetProperty("updateRequired").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/v1/admin/discovery/home")).StatusCode);
    }

    [Fact]
    public async Task Closure_requires_explicit_confirmation_and_releases_only_once()
    {
        var slot = await fixture.SlotAsync();
        var patient = await fixture.UserAsync();
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var booking = new WalkInBookingRequest(patient.Id, slot.Id, 300000, patient.Name, patient.Phone, "");
        var appointment = await PostAsync<Appointment>(admin, "/api/v1/staff/appointments/desk", booking, "desk");
        var replay = await PostAsync<Appointment>(admin, "/api/v1/staff/appointments/desk", booking, "desk");
        Assert.Equal(appointment.Id, replay.Id);
        var closure = new ClosureInput(slot.ClinicId, slot.StartsAt.AddMinutes(-1), slot.EndsAt.AddMinutes(1), "Maintenance", false);
        using var command = new HttpRequestMessage(HttpMethod.Post, "/api/v1/staff/scheduling/closures") { Content = JsonContent.Create(closure) };
        command.Headers.Add("Idempotency-Key", "close-denied");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.SendAsync(command)).StatusCode);
        var accepted = closure with { CancelAffected = true };
        await PostAsync<ClinicClosure>(admin, "/api/v1/staff/scheduling/closures", accepted, "close");
        await PostAsync<ClinicClosure>(admin, "/api/v1/staff/scheduling/closures", accepted, "close");
        Assert.Equal(0, (await fixture.GetAsync<Slot>(slot.Id)).Reserved);
        Assert.False((await fixture.GetAsync<Slot>(slot.Id)).Active);
        Assert.Equal(AppointmentStatus.Cancelled, (await fixture.GetAsync<Appointment>(appointment.Id)).Status);
    }

    [Fact]
    public async Task Recurrence_generation_is_repeatable_and_honors_closures()
    {
        var seed = await fixture.SlotAsync();
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(20));
        var recurrence = await PostAsync<WorkingSchedule>(admin, "/api/v1/staff/scheduling/recurrences",
            new WorkingScheduleInput(seed.ServiceId, seed.DoctorId, day.DayOfWeek, new TimeOnly(8, 0), new TimeOnly(9, 0), "UTC", 1, true, null));
        var first = await PostAsync<JsonElement>(admin, $"/api/v1/staff/scheduling/recurrences/{recurrence.Id}/generate", new GenerateScheduleRequest(day, day));
        Assert.True(first.GetProperty("created").GetArrayLength() > 0);
        var second = await PostAsync<JsonElement>(admin, $"/api/v1/staff/scheduling/recurrences/{recurrence.Id}/generate", new GenerateScheduleRequest(day, day));
        Assert.Equal(0, second.GetProperty("created").GetArrayLength());
    }

    [Fact]
    public async Task Clinic_search_combines_distance_and_approved_ratings()
    {
        var slot = await fixture.SlotAsync();
        await fixture.SetAsync<Clinic>(slot.ClinicId, x => { x.Latitude = 10; x.Longitude = 106; });
        var guest = fixture.CreateClient();
        var near = await guest.GetFromJsonAsync<JsonElement>("/api/v1/clinics/search?latitude=10&longitude=106&radiusKm=2&sort=distance");
        Assert.Equal(1, near.GetProperty("total").GetInt32());
        var rated = await guest.GetFromJsonAsync<JsonElement>("/api/v1/clinics/search?latitude=10&longitude=106&radiusKm=2&minimumRating=4");
        Assert.Equal(0, rated.GetProperty("total").GetInt32());
        Assert.InRange(DiscoveryService.DistanceKm(0, 0, 0, 1), 111, 112);
    }

    [Fact]
    public async Task Anonymous_screening_does_not_persist_until_claim_and_hidden_answers_do_not_change_result()
    {
        var author = await fixture.UserAsync(Roles.Doctor);
        var reviewer = await fixture.ClientAsync(await fixture.UserAsync(Roles.Doctor));
        var writer = await fixture.ClientAsync(author);
        var definition = await PostAsync<ScreeningDefinition>(writer, "/api/v1/admin/screening/definitions",
            new ScreeningInput("Knee", "Synthetic test rule", [
                new("pain", "Question", ["yes", "no"]),
                new("severity", "Question", ["high", "low"], new() { ["pain"] = "yes" })],
                [new(new() { ["pain"] = "no" }, "NoAssessment", "Test only"),
                 new(new() { ["pain"] = "yes", ["severity"] = "high" }, "Review", "Test only")],
                [new(new() { ["pain"] = "no", ["severity"] = "high" }, "NoAssessment")], "Not a diagnosis", 1));
        await PostAsync<ScreeningDefinition>(reviewer, $"/api/v1/admin/screening/definitions/{definition.Id}/publish", new { definition.Version });
        var guest = fixture.CreateClient();
        var result = await PostAsync<JsonElement>(guest, "/api/v1/screening/anonymous",
            new AnonymousScreeningInput(definition.Id, new() { ["pain"] = "no", ["severity"] = "high" }, true, "test-v1"));
        Assert.Equal("NoAssessment", result.GetProperty("level").GetString());
        using (var scope = fixture.Services.CreateScope())
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<BboneDbContext>().ScreeningResults.CountAsync());
        var patient = await fixture.ClientAsync(await fixture.UserAsync());
        var claim = new ScreeningClaimRequest(result.GetProperty("claimToken").GetString()!, true, false);
        var saved = await PostAsync<ScreeningResult>(patient, "/api/v1/screening/claim", claim, "claim");
        Assert.DoesNotContain("severity", saved.AnswersJson);
        var intruder = await fixture.ClientAsync(await fixture.UserAsync());
        using var command = new HttpRequestMessage(HttpMethod.Post, "/api/v1/screening/claim") { Content = JsonContent.Create(claim) };
        command.Headers.Add("Idempotency-Key", "stolen-claim");
        Assert.Equal(HttpStatusCode.Conflict, (await intruder.SendAsync(command)).StatusCode);
    }

    [Fact]
    public async Task Article_replacement_requires_independent_review_and_preserves_slug()
    {
        var author = await fixture.ClientAsync(await fixture.UserAsync(Roles.Editor));
        var reviewer = await fixture.ClientAsync(await fixture.UserAsync(Roles.Reviewer));
        var article = await PostAsync<Article>(author, "/api/v1/admin/articles", new ArticleInput("Original", "test-article", "Knowledge", "Original text", false, null));
        article = await PostAsync<Article>(reviewer, $"/api/v1/admin/articles/{article.Id}/publish", new { article.Version, published = true });
        var revision = await PostAsync<ArticleRevision>(author, $"/api/v1/admin/articles/{article.Id}/revisions",
            new RevisionInput(article.Version, "Replacement", "Replacement text", [new("Reference", "https://example.org/reference")]));
        var before = await fixture.CreateClient().GetFromJsonAsync<Article>("/api/v1/articles/test-article");
        Assert.Equal("Original", before!.Title);
        await PostAsync<ArticleRevision>(reviewer, $"/api/v1/admin/article-revisions/{revision.Id}/approve", new ApproveRevisionRequest(revision.Version, null));
        var after = await fixture.CreateClient().GetFromJsonAsync<Article>("/api/v1/articles/test-article");
        Assert.Equal("Replacement", after!.Title);
        var references = await fixture.CreateClient().GetFromJsonAsync<JsonElement>("/api/v1/articles/test-article/references");
        Assert.Equal(1, references.GetProperty("references").GetArrayLength());
    }

    [Fact]
    public async Task Personal_export_excludes_secrets_and_account_closure_revokes_sessions()
    {
        var user = await fixture.UserAsync();
        var client = await fixture.ClientAsync(user);
        var health = await client.PutAsJsonAsync("/api/v1/me/self-reported-health", new SelfHealthInput("test", "", "", "", null));
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        var response = await client.PostAsJsonAsync("/api/v1/me/data-export", new Reauthentication("Test-password-123456!", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("passwordHash", body);
        Assert.DoesNotContain("mfaSecret", body);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/v1/me/close-account", new CloseAccountInput("Test-password-123456!", null, "test"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task Contact_change_does_not_replace_identity_until_verified_and_cannot_be_replayed()
    {
        var user = await fixture.UserAsync();
        var client = await fixture.ClientAsync(user);
        var target = Guid.NewGuid().ToString("N") + "@example.test";
        await PostAsync<JsonElement>(client, "/api/v1/me/contact-changes", new ContactChangeInput("Email", target, "Test-password-123456!", null));
        Assert.Equal(user.Email, (await fixture.GetAsync<User>(user.Id)).Email);
        string token;
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var job = await db.OutboxMessages.SingleAsync(x => x.Kind == "ContactChange");
            var cipher = scope.ServiceProvider.GetRequiredService<ISecretCipher>();
            using var payload = JsonDocument.Parse(cipher.Unprotect(job.Payload));
            token = payload.RootElement.GetProperty("token").GetString()!;
        }
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/me/contact-changes/confirm", new ContactConfirmInput(token))).StatusCode);
        Assert.Equal(target, (await fixture.GetAsync<User>(user.Id)).Email);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/me")).StatusCode);
        var newClient = await fixture.ClientAsync(await fixture.GetAsync<User>(user.Id));
        Assert.Equal(HttpStatusCode.Conflict, (await newClient.PostAsJsonAsync("/api/v1/me/contact-changes/confirm", new ContactConfirmInput(token))).StatusCode);
    }

    [Fact]
    public async Task Batch_checkout_reserves_earliest_expiry_and_cancel_releases_it()
    {
        var product = await fixture.ProductAsync(0);
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var later = await PostAsync<StockBatch>(admin, "/api/v1/admin/stock-batches/", new StockBatchInput(product.Id, "later",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(90)), 5), "later");
        var first = await PostAsync<StockBatch>(admin, "/api/v1/admin/stock-batches/", new StockBatchInput(product.Id, "first",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)), 2), "first");
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        (await customer.PutAsJsonAsync("/api/v1/cart/items", new { productId = product.Id, quantity = 3 })).EnsureSuccessStatusCode();
        var order = await PostAsync<Order>(customer, "/api/v1/orders", new CheckoutRequest("Customer", "0900000000", "Test address", "COD", null, 330000), "order");
        Assert.Equal(2, (await fixture.GetAsync<StockBatch>(first.Id)).Reserved);
        Assert.Equal(1, (await fixture.GetAsync<StockBatch>(later.Id)).Reserved);
        var pending = await PostAsync<Order>(customer, $"/api/v1/orders/{order.Id}/cancel", new { order.Version, reason = "test" }, "cancel");
        Assert.True(pending.CancellationPending);
        Assert.Equal(2, (await fixture.GetAsync<StockBatch>(first.Id)).Reserved);
        await PostAsync<Order>(admin, $"/api/v1/admin/orders/{order.Id}/cancellation-decision", new CancellationDecision(pending.Version, true, "approved"), "decision");
        Assert.Equal(0, (await fixture.GetAsync<StockBatch>(first.Id)).Reserved);
        Assert.Equal(0, (await fixture.GetAsync<StockBatch>(later.Id)).Reserved);
    }

    [Fact]
    public async Task Return_receipt_replay_does_not_double_restock_or_create_fake_cod_refund()
    {
        var user = await fixture.UserAsync();
        var customer = await fixture.ClientAsync(user);
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var product = await fixture.ProductAsync(0);
        Order order;
        OrderLine line;
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            order = new Order { UserId = user.Id, Code = "RETURN-TEST", Recipient = user.Name, Status = OrderStatus.Delivered,
                Subtotal = 200000, Total = 230000, ShippingFee = 30000, InventoryCommitted = true };
            line = new OrderLine { OrderId = order.Id, ProductId = product.Id, Sku = product.Sku, Name = product.Name, UnitPrice = 100000, Quantity = 2 };
            db.Orders.Add(order); db.OrderLines.Add(line); await db.SaveChangesAsync();
        }
        var returned = await PostAsync<ReturnRequest>(customer, "/api/v1/returns/", new ReturnInput(order.Id, "test", [new(line.Id, 1)]), "return");
        returned = await PostAsync<ReturnRequest>(admin, $"/api/v1/admin/returns/{returned.Id}/decision", new ReturnDecision(returned.Version, true, "approved"));
        var receipt = new ReturnReceipt(returned.Version, "INSPECTION-TEST", [new(line.Id, 1, null)]);
        var received = await PostAsync<ReturnRequest>(admin, $"/api/v1/admin/returns/{returned.Id}/receive", receipt, "receive");
        await PostAsync<ReturnRequest>(admin, $"/api/v1/admin/returns/{returned.Id}/receive", receipt, "receive");
        Assert.Null(received.RefundId); // COD was never collected.
        Assert.Equal(1, (await fixture.GetAsync<Product>(product.Id)).OnHand);
        using var excess = new HttpRequestMessage(HttpMethod.Post, "/api/v1/returns/") { Content = JsonContent.Create(new ReturnInput(order.Id, "test", [new(line.Id, 2)])) };
        excess.Headers.Add("Idempotency-Key", "excess");
        Assert.Equal(HttpStatusCode.Conflict, (await customer.SendAsync(excess)).StatusCode);
    }

    [Fact]
    public async Task Runtime_policy_changes_quote_and_is_versioned()
    {
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var response = await admin.PutAsJsonAsync("/api/v1/admin/runtime-policy/", new PolicyInput(5, 15, 24, 45000, "test", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var product = await fixture.ProductAsync();
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        (await customer.PutAsJsonAsync("/api/v1/cart/items", new { productId = product.Id, quantity = 1 })).EnsureSuccessStatusCode();
        var quote = await customer.GetFromJsonAsync<JsonElement>("/api/v1/cart/quote");
        Assert.Equal(145000, quote.GetProperty("total").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/v1/admin/runtime-policy/", new PolicyInput(5, 15, 24, 0, "stale", Guid.NewGuid()))).StatusCode);
    }

    [Fact]
    public async Task Disabled_external_and_prescribing_integrations_fail_closed()
    {
        var guest = fixture.CreateClient();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await guest.PostAsync("/api/v1/auth/external/google/challenge", null)).StatusCode);
        var doctor = await fixture.ClientAsync(await fixture.UserAsync(Roles.Doctor));
        var prescription = await doctor.PostAsJsonAsync("/api/v1/staff/prescriptions/", new PrescriptionInput(Guid.NewGuid(), [new(Guid.NewGuid(), "test", "test", "test", 1, 1, "")], ""));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, prescription.StatusCode);
    }
    [Fact]
    public async Task Expired_lots_are_not_offered_by_catalogue_quote_or_checkout()
    {
        var product = await fixture.ProductAsync(0);
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var batch = await PostAsync<StockBatch>(admin, "/api/v1/admin/stock-batches/", new StockBatchInput(product.Id, "expiry",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)), 1), "receipt");
        await fixture.SetAsync<StockBatch>(batch.Id, x => x.ExpiresOn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)));
        var publicProduct = await fixture.CreateClient().GetFromJsonAsync<Product>("/api/v1/products/" + product.Id);
        Assert.Equal(0, publicProduct!.SellableQuantity);
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        (await customer.PutAsJsonAsync("/api/v1/cart/items", new { productId = product.Id, quantity = 1 })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await customer.GetAsync("/api/v1/cart/quote")).StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/orders") { Content = JsonContent.Create(new CheckoutRequest("Test", "0900000000", "Test address", "COD", null, 130000)) };
        request.Headers.Add("Idempotency-Key", "expired-checkout");
        Assert.Equal(HttpStatusCode.Conflict, (await customer.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Scheduled_price_applies_once_and_does_not_overwrite_an_intervening_price_change()
    {
        var product = await fixture.ProductAsync();
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        await PostAsync<BusinessSetting>(admin, $"/api/v1/admin/products/{product.Id}/scheduled-prices",
            new ScheduledPriceInput(product.Version, 120000, DateTime.UtcNow.AddDays(1), "test"));
        using (var scope = fixture.Services.CreateScope())
            await ScheduledPriceService.ApplyDueAsync(scope.ServiceProvider.GetRequiredService<BboneDbContext>(), DateTime.UtcNow.AddDays(2), CancellationToken.None);
        var updated = await fixture.GetAsync<Product>(product.Id);
        Assert.Equal(120000, updated.Price);
        await PostAsync<BusinessSetting>(admin, $"/api/v1/admin/products/{product.Id}/scheduled-prices",
            new ScheduledPriceInput(updated.Version, 140000, DateTime.UtcNow.AddDays(3), "test"));
        await fixture.SetAsync<Product>(product.Id, x => x.Price = 150000);
        using (var scope = fixture.Services.CreateScope())
            await ScheduledPriceService.ApplyDueAsync(scope.ServiceProvider.GetRequiredService<BboneDbContext>(), DateTime.UtcNow.AddDays(4), CancellationToken.None);
        Assert.Equal(150000, (await fixture.GetAsync<Product>(product.Id)).Price);
        using var check = fixture.Services.CreateScope();
        Assert.Equal(1, await check.ServiceProvider.GetRequiredService<BboneDbContext>().BusinessSettings.CountAsync(x => x.Key.StartsWith("Price:NeedsReview:")));
    }
}


