using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Bbone.Tests;

public sealed class LegacyIdempotencyTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new();
    private static readonly JsonSerializerOptions HttpJson = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public Task InitializeAsync() => fixture.InitializeAsync();

    public Task DisposeAsync()
    {
        fixture.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Pre_refactor_idempotency_records_still_replay_after_parameter_renaming()
    {
        var user = await fixture.UserAsync();
        var client = await fixture.ClientAsync(user);
        var slot = await fixture.SlotAsync();
        async Task<T> Post<T>(string path, object body, string key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1" + path)
            {
                Content = JsonContent.Create(body, options: HttpJson)
            };
            request.Headers.Add("Idempotency-Key", key);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return JsonSerializer.Deserialize<T>(await response.Content.ReadAsStringAsync(), HttpJson)!;
        }

        var hold = await Post<BookingHold>("/appointments/holds/" + slot.Id, new { }, "hold");
        var appointment = await Post<Appointment>("/appointments/", new ConfirmBooking(hold.Id, "Synthetic patient", "0900000000", "", 300000), "booking");
        var change = new BookingChange(appointment.Version, "Legacy cancellation");
        await fixture.SetAsync<Appointment>(appointment.Id, entity => entity.Status = AppointmentStatus.Cancelled);
        var cancelled = await fixture.GetAsync<Appointment>(appointment.Id);
        // This payload shape was persisted before r was renamed to request.
        var legacyPayload = JsonSerializer.Serialize(new
            {
                id = appointment.Id,
                r = change
            }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using (var scope = fixture.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            database.IdempotencyRecords.Add(new IdempotencyRecord
                {
                    UserId = user.Id,
                    Scope = "booking-cancel",
                    Key = "legacy-cancel",
                    RequestHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(legacyPayload))),
                    ResponseJson = JsonSerializer.Serialize(cancelled, new JsonSerializerOptions(JsonSerializerDefaults.Web))
                });
            await database.SaveChangesAsync();
        }

        var replay = await Post<Appointment>("/appointments/" + appointment.Id + "/cancel", new
            {
                change.Version,
                change.Reason
            }, "legacy-cancel");
        Assert.Equal(cancelled.Version, replay.Version);
        Assert.Equal(AppointmentStatus.Cancelled, replay.Status);
    }
}
