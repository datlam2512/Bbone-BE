using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bbone.Domain;

namespace Bbone.Tests;
public sealed class BookingAvailabilityTests : IAsyncLifetime
{
    private readonly ApiFixture fixture = new();
    public Task InitializeAsync() => fixture.InitializeAsync();
    public Task DisposeAsync() { fixture.Dispose(); return Task.CompletedTask; }

    [Fact]
    public async Task Availability_uses_Vietnam_date_and_release_is_owned_and_idempotent()
    {
        var slot = await fixture.SlotAsync(2);
        var start = DateTime.UtcNow.Date.AddDays(7).AddHours(18);
        await fixture.SetAsync<Slot>(slot.Id, x => { x.StartsAt = start; x.EndsAt = start.AddMinutes(30); });
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        var other = await fixture.ClientAsync(await fixture.UserAsync());
        var range = $"from={Uri.EscapeDataString(start.Date.ToString("O"))}&to={Uri.EscapeDataString(start.Date.AddDays(2).ToString("O"))}";
        var url = $"/api/v1/services/{slot.ServiceId}/availability?{range}";
        using var available = JsonDocument.Parse(await customer.GetStringAsync(url));
        Assert.Equal(start.AddHours(7).Date, available.RootElement[0].GetProperty("date").GetDateTime());
        Assert.Equal(2, available.RootElement[0].GetProperty("available").GetInt32());
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/appointments/holds/{slot.Id}");
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var response = await customer.SendAsync(request);
        response.EnsureSuccessStatusCode();
        using var hold = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = hold.RootElement.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/v1/appointments/holds/{id}")).StatusCode);
        Assert.Equal(1, (await fixture.GetAsync<Slot>(slot.Id)).Reserved);

        using var otherRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/appointments/holds/{slot.Id}");
        otherRequest.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        using var otherResponse = await other.SendAsync(otherRequest);
        otherResponse.EnsureSuccessStatusCode();
        using var otherHold = JsonDocument.Parse(await otherResponse.Content.ReadAsStringAsync());
        var otherId = otherHold.RootElement.GetProperty("id").GetGuid();
        var slotsUrl = $"/api/v1/services/{slot.ServiceId}/slots?{range}";
        using var defaultSlots = JsonDocument.Parse(await customer.GetStringAsync(slotsUrl));
        using var allSlots = JsonDocument.Parse(await customer.GetStringAsync(slotsUrl + "&includeFull=true"));
        Assert.Equal(0, defaultSlots.RootElement.GetProperty("total").GetInt32());
        Assert.Equal(slot.Id, allSlots.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.NoContent, (await other.DeleteAsync($"/api/v1/appointments/holds/{otherId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await customer.DeleteAsync($"/api/v1/appointments/holds/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await customer.DeleteAsync($"/api/v1/appointments/holds/{id}")).StatusCode);
        Assert.Equal(0, (await fixture.GetAsync<Slot>(slot.Id)).Reserved);
    }

    [Fact]
    public async Task Manager_can_see_closed_and_full_slots_while_customer_cannot_read_staff_schedules()
    {
        var slot = await fixture.SlotAsync();
        await fixture.SetAsync<Slot>(slot.Id, x => { x.Active = false; });
        var admin = await fixture.ClientAsync(await fixture.UserAsync(Roles.Admin));
        var customer = await fixture.ClientAsync(await fixture.UserAsync());
        var range = $"from={Uri.EscapeDataString(DateTime.UtcNow.ToString("O"))}&to={Uri.EscapeDataString(DateTime.UtcNow.AddDays(14).ToString("O"))}";
        var url = $"/api/v1/staff/slots?clinicId={slot.ClinicId}&{range}";
        using var result = JsonDocument.Parse(await admin.GetStringAsync(url));
        Assert.Equal(1, result.RootElement.GetProperty("total").GetInt32());
        Assert.False(result.RootElement.GetProperty("items")[0].GetProperty("active").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync($"/api/v1/staff/clinics/{slot.ClinicId}/doctors")).StatusCode);
    }
}
