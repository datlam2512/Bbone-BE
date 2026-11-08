using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Background;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bbone.Tests;

public sealed class SrsSecurityWorkflowTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new(simulation: true, extendedIntegrations: true);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }

    private static async Task<T> PostAsync<T>(HttpClient client, string path, object input, string? key = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(input, options: Json) };
        if (key != null) request.Headers.Add("Idempotency-Key", key);
        var response = await client.SendAsync(request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    [Fact]
    public async Task External_login_rejects_replay_and_never_automatically_links_existing_email()
    {
        var guest = fixture.CreateClient();
        var challenge = await PostAsync<JsonElement>(guest, "/api/v1/auth/external/google/challenge", new { });
        var nonce = challenge.GetProperty("nonce").GetString()!;
        var input = new ExternalLoginInput(challenge.GetProperty("id").GetGuid(), nonce,
            "sub-1|external@example.test|" + nonce, "test-v1");
        var session = await PostAsync<TokenPair>(guest, "/api/v1/auth/external/google/login", input);
        Assert.NotEmpty(session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/v1/auth/external/google/login", input)).StatusCode);
        var existing = await fixture.UserAsync();
        var second = await PostAsync<JsonElement>(guest, "/api/v1/auth/external/google/challenge", new { });
        var nextNonce = second.GetProperty("nonce").GetString()!;
        var collision = new ExternalLoginInput(second.GetProperty("id").GetGuid(), nextNonce,
            "sub-2|" + existing.Email + "|" + nextNonce, "test-v1");
        Assert.Equal(HttpStatusCode.Conflict, (await guest.PostAsJsonAsync("/api/v1/auth/external/google/login", collision)).StatusCode);
    }

    [Fact]
    public async Task Explicit_external_link_requires_reauthentication_and_nonce_for_current_user()
    {
        var user = await fixture.UserAsync();
        var client = await fixture.ClientAsync(user);
        var challenge = await PostAsync<JsonElement>(client, "/api/v1/me/external-identities/google/challenge", new { });
        var nonce = challenge.GetProperty("nonce").GetString()!;
        var input = new ExternalLinkInput(challenge.GetProperty("id").GetGuid(), nonce, "linked-sub|" + user.Email + "|" + nonce,
            "Test-password-123456!", null);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/me/external-identities/google/link", input)).StatusCode);
        var guest = fixture.CreateClient();
        var login = await PostAsync<JsonElement>(guest, "/api/v1/auth/external/google/challenge", new { });
        var loginNonce = login.GetProperty("nonce").GetString()!;
        var session = await PostAsync<TokenPair>(guest, "/api/v1/auth/external/google/login",
            new ExternalLoginInput(login.GetProperty("id").GetGuid(), loginNonce, "linked-sub|" + user.Email + "|" + loginNonce, "test-v1"));
        Assert.NotEmpty(session.AccessToken);
        using var scope = fixture.Services.CreateScope();
        Assert.Single(await scope.ServiceProvider.GetRequiredService<BboneDbContext>().Users.Where(x => x.Email == user.Email).ToListAsync());
    }

    [Fact]
    public async Task Prescription_uses_signed_drug_snapshot_and_patient_access_is_checked()
    {
        var slot = await fixture.SlotAsync();
        var patient = await fixture.UserAsync();
        var doctorUser = await fixture.GetAsync<User>(slot.DoctorId);
        var doctor = await fixture.ClientAsync(doctorUser);
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var medication = await PostAsync<Medication>(admin, "/api/v1/admin/medications/",
            new MedicationInput("SYNTHETIC-TEST", "Synthetic test item", "Test only", "unit", true, null));
        ClinicalRecord record;
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var appointment = new Appointment { Code = "RX-TEST", UserId = patient.Id, ClinicId = slot.ClinicId, SlotId = slot.Id, DoctorId = slot.DoctorId, StartsAt = slot.StartsAt, EndsAt = slot.EndsAt };
            var encounter = new Encounter { AppointmentId = appointment.Id, ClinicId = slot.ClinicId, DoctorId = slot.DoctorId, PatientId = patient.Id };
            record = new ClinicalRecord { EncounterId = encounter.Id, AuthorId = slot.DoctorId, Notes = "Synthetic data", SignedAt = DateTime.UtcNow, PublishedToPatient = true };
            db.Appointments.Add(appointment); db.Encounters.Add(encounter); db.ClinicalRecords.Add(record); await db.SaveChangesAsync();
        }
        var draft = await PostAsync<Prescription>(doctor, "/api/v1/staff/prescriptions/",
            new PrescriptionInput(record.Id, [new(medication.Id, "TEST", "TEST", "TEST", 1, 1, "")], "Synthetic test, no medical use"));
        var patientClient = await fixture.ClientAsync(patient);
        Assert.Equal(HttpStatusCode.NotFound, (await patientClient.GetAsync("/api/v1/prescriptions/" + draft.Id)).StatusCode);
        var signed = await PostAsync<Prescription>(doctor, $"/api/v1/staff/prescriptions/{draft.Id}/sign",
            new PrescriptionSignInput(draft.Version, true), "sign");
        Assert.NotNull(signed.SignedAt);
        using var certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(signed.Certificate));
        using var publicKey = certificate.GetRSAPublicKey();
        Assert.True(publicKey!.VerifyData(Encoding.UTF8.GetBytes(signed.CanonicalPayload), Convert.FromBase64String(signed.Signature),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        Assert.Equal(HttpStatusCode.OK, (await patientClient.GetAsync("/api/v1/prescriptions/" + draft.Id)).StatusCode);
        var intruder = await fixture.ClientAsync(await fixture.UserAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.GetAsync("/api/v1/prescriptions/" + draft.Id)).StatusCode);
        await Assert.ThrowsAsync<BusinessException>(() => fixture.SetAsync<Prescription>(draft.Id, x => x.Note = "tampered"));
    }

    [Fact]
    public async Task Attachment_is_scanned_and_download_requires_current_object_access()
    {
        var customer = await fixture.UserAsync();
        var client = await fixture.ClientAsync(customer);
        ReturnRequest returned;
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var order = new Order { Code = "FILE-TEST", UserId = customer.Id };
            returned = new ReturnRequest { OrderId = order.Id, UserId = customer.Id, Reason = "test" };
            db.Orders.Add(order); db.ReturnRequests.Add(returned); await db.SaveChangesAsync();
        }
        using var form = new MultipartFormDataContent();
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.4 synthetic test file");
        var file = new ByteArrayContent(bytes); file.Headers.ContentType = new("application/pdf");
        form.Add(file, "file", "test.pdf");
        var response = await client.PostAsync($"/api/v1/attachments/Return/{returned.Id}", form);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var metadata = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = metadata.GetProperty("id").GetGuid();
        Assert.Equal(bytes, await client.GetByteArrayAsync("/api/v1/attachments/" + id));
        var other = await fixture.ClientAsync(await fixture.UserAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/api/v1/attachments/" + id)).StatusCode);
        using var infected = new MultipartFormDataContent();
        var infectedFile = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-EICAR")); infectedFile.Headers.ContentType = new("application/pdf");
        infected.Add(infectedFile, "file", "infected.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsync($"/api/v1/attachments/Return/{returned.Id}", infected)).StatusCode);
    }

    [Fact]
    public async Task Cash_refund_requires_finance_evidence_and_report_preserves_collection_date()
    {
        var customer = await fixture.UserAsync();
        var finance = await fixture.ClientAsync(await fixture.UserAsync(Roles.Finance));
        Refund refund;
        Payment payment;
        using (var scope = fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var order = new Order { UserId = customer.Id, Code = "CASH-TEST", Status = OrderStatus.Completed, Subtotal = 100000, Total = 100000, PaymentStatus = PaymentStatus.Paid };
            payment = new Payment { OrderId = order.Id, Amount = 100000, Provider = "COD", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-10) };
            refund = new Refund { PaymentId = payment.Id, RequestedBy = customer.Id, Amount = 40000 };
            db.Orders.Add(order); db.Payments.Add(payment); db.Refunds.Add(refund); await db.SaveChangesAsync();
        }
        var input = new ManualRefundInput(refund.Version, "RECEIPT-TEST");
        var result = await PostAsync<Refund>(finance, $"/api/v1/admin/refunds/{refund.Id}/cod-evidence", input, "refund");
        await PostAsync<Refund>(finance, $"/api/v1/admin/refunds/{refund.Id}/cod-evidence", input, "refund");
        Assert.Equal(RefundStatus.Succeeded, result.Status);
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("O"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(1).ToString("O"));
        var report = await finance.GetFromJsonAsync<PeriodReport>($"/api/v1/admin/reports/period?from={from}&to={to}");
        Assert.Equal(0, report!.Paid);
        Assert.Equal(40000, report.Refunded);
        Assert.Equal(-40000, report.NetCollected);
    }
    [Fact]
    public async Task Staff_invitation_requires_email_token_and_totp_before_activation()
    {
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var invitation = await PostAsync<JsonElement>(admin, "/api/v1/admin/staff-invitations",
            new StaffInvitationInput("invited@example.test", "Invited staff", Roles.Editor, []));
        var userId = invitation.GetProperty("id").GetGuid();
        Assert.False((await fixture.GetAsync<User>(userId)).Active);
        string token;
        using (var scope = fixture.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            var cipher = scope.ServiceProvider.GetRequiredService<ISecretCipher>();
            var job = await database.OutboxMessages.SingleAsync(x => x.Kind == "Identity");
            using var payload = JsonDocument.Parse(cipher.Unprotect(job.Payload));
            token = payload.RootElement.GetProperty("token").GetString()!;
        }
        var guest = fixture.CreateClient();
        var enrollment = await PostAsync<JsonElement>(guest, "/api/v1/auth/invitations/enroll", new InvitationEnrollmentInput(token));
        var secret = enrollment.GetProperty("secret").GetString()!;
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = string.Concat(secret.TrimEnd('=').Select(c => Convert.ToString(alphabet.IndexOf(c), 2).PadLeft(5, '0')));
        var key = Enumerable.Range(0, bits.Length / 8).Select(i => Convert.ToByte(bits.Substring(i * 8, 8), 2)).ToArray();
        var counter = BitConverter.GetBytes(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        if (BitConverter.IsLittleEndian) Array.Reverse(counter);
        var digest = HMACSHA1.HashData(key, counter);
        var offset = digest[^1] & 15;
        var value = ((digest[offset] & 127) << 24) | (digest[offset + 1] << 16) | (digest[offset + 2] << 8) | digest[offset + 3];
        var code = (value % 1000000).ToString("D6");
        var accept = new InvitationAcceptInput(token, "Invited-password-123456!", code);
        Assert.Equal(HttpStatusCode.NoContent, (await guest.PostAsJsonAsync("/api/v1/auth/invitations/accept", accept)).StatusCode);
        var activated = await fixture.GetAsync<User>(userId);
        Assert.True(activated.Active && activated.Verified && activated.MfaEnabled);
        Assert.Equal(HttpStatusCode.Gone, (await guest.PostAsJsonAsync("/api/v1/auth/invitations/accept", accept)).StatusCode);
    }
}

