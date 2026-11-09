using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

/// <summary>Optional HTTPS bridge to a chosen SMS/push provider. Disabled unless explicitly configured.</summary>
public sealed class NotificationBridgeOptions
{
    public string Endpoint { get; set; } = "";
    public string ApiKey { get; set; } = "";
}

public sealed class TransactionalMessageDispatcher(IBboneDb database, EmailMessageTransport email,
    ISecretCipher cipher, ITokenIssuer tokens, IOptions<NotificationBridgeOptions> bridge, IHttpClientFactory clients) : IMessageTransport
{
    public async Task SendAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        if (message.Kind == "ContactChange")
        {
            using var payload = JsonDocument.Parse(cipher.Unprotect(message.Payload));
            var change = Guard.Found(await database.ContactChanges.FindAsync([payload.RootElement.GetProperty("changeId").GetGuid()], cancellationToken));
            if (change.UsedAt != null || change.ExpiresAt <= DateTime.UtcNow) return;
            if (change.Kind == "Email") { await email.SendAsync(message, cancellationToken); return; }
            await SendBridgeAsync(message.Id, "sms", change.Value, "BBONE verification: " + payload.RootElement.GetProperty("token").GetString(), cancellationToken);
            return;
        }
        if (message.Kind != "Notification") { await email.SendAsync(message, cancellationToken); return; }
        using var document = JsonDocument.Parse(message.Payload);
        if (document.RootElement.TryGetProperty("appointmentId", out var appointmentId))
        {
            var appointment = await database.Appointments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == appointmentId.GetGuid(), cancellationToken);
            var expected = document.RootElement.GetProperty("appointmentStartsAt").GetDateTime();
            if (appointment == null || appointment.Status != AppointmentStatus.Confirmed || appointment.StartsAt != expected || appointment.StartsAt <= DateTime.UtcNow) return;
        }
        var userId = document.RootElement.GetProperty("userId").GetGuid();
        var user = await database.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Active, cancellationToken);
        if (user == null) return;
        var preference = await database.NotificationPreferences.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (preference == null) return; // Inbox remains the guaranteed channel; external channels are opt-in.
        if (preference.Email && user.Verified)
            await DeliverOnceAsync(message.Id, "email", user.Email, () => email.SendAsync(message, cancellationToken), cancellationToken);
        if (preference.Sms && user.PhoneVerified && user.Phone.StartsWith('+'))
            await DeliverOnceAsync(message.Id, "sms", user.Phone,
                () => SendBridgeAsync(message.Id, "sms", user.Phone, "Ban co cap nhat moi tren BBONE. Vui long mo ung dung.", cancellationToken), cancellationToken);
        if (preference.Push)
        {
            var consent = await database.Consents.Where(x => x.UserId == userId && x.Purpose == "Push")
                .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
            if (consent?.Granted != true) return;
            var validSessions = database.Sessions.Where(x => x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow).Select(x => x.Id);
            foreach (var device in await database.DeviceRegistrations.Where(x => x.UserId == userId && x.Active && validSessions.Contains(x.SessionId)).ToListAsync(cancellationToken))
            {
                var token = cipher.Unprotect(device.ProtectedToken);
                try
                {
                    await DeliverOnceAsync(message.Id, "push", token,
                        () => SendBridgeAsync(message.Id, "push", token, "Ban co cap nhat moi tren BBONE.", cancellationToken), cancellationToken);
                }
                catch (BusinessException ex) when (ex.Code == "DEVICE_TOKEN_INVALID")
                {
                    device.Active = false;
                    device.ProtectedToken = "";
                    await database.SaveChangesAsync(cancellationToken);
                }
            }
        }
    }

    private async Task DeliverOnceAsync(Guid messageId, string channel, string recipient, Func<Task> send, CancellationToken cancellationToken)
    {
        var hash = tokens.Hash(recipient);
        var delivery = await database.ChannelDeliveries.SingleOrDefaultAsync(x => x.OutboxMessageId == messageId && x.Channel == channel && x.RecipientHash == hash, cancellationToken);
        if (delivery?.SentAt != null) return;
        if (delivery == null)
        {
            delivery = new ChannelDelivery { OutboxMessageId = messageId, Channel = channel, RecipientHash = hash };
            database.ChannelDeliveries.Add(delivery);
            await database.SaveChangesAsync(cancellationToken);
        }
        await send();
        delivery.SentAt = DateTime.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task SendBridgeAsync(Guid id, string channel, string recipient, string text, CancellationToken cancellationToken)
    {
        var settings = bridge.Value;
        Guard.Against(!Uri.TryCreate(settings.Endpoint, UriKind.Absolute, out var uri) || uri.Scheme != "https" ||
            string.IsNullOrWhiteSpace(settings.ApiKey), "CHANNEL_NOT_CONFIGURED", "SMS/push chưa có nhà cung cấp.", 503);
        using var request = new HttpRequestMessage(HttpMethod.Post, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Headers.Add("Idempotency-Key", id + ":" + channel + ":" + tokens.Hash(recipient));
        request.Content = JsonContent.Create(new { channel, recipient, text });
        using var response = await clients.CreateClient("notifications").SendAsync(request, cancellationToken);
        Guard.Against(channel == "push" && response.StatusCode is System.Net.HttpStatusCode.Gone or System.Net.HttpStatusCode.NotFound, "DEVICE_TOKEN_INVALID", "Token thiết bị không còn hợp lệ.", 410);
        Guard.Against(!response.IsSuccessStatusCode, "CHANNEL_PROVIDER_FAILED", "Nhà cung cấp chưa xác nhận gửi tin.", 503);
    }
}


