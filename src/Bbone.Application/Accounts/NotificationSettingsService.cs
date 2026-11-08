using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class NotificationSettingsService(IBboneDb database, IActor actor, ITokenIssuer tokens,
    ISecretCipher cipher, ApplicationOperations operations)
{
    public Task<NotificationPreference?> GetAsync(CancellationToken cancellationToken) =>
        database.NotificationPreferences.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == actor.UserId, cancellationToken);

    public async Task<NotificationPreference> SaveAsync(PreferenceInput request, CancellationToken cancellationToken)
    {
        var preference = await database.NotificationPreferences.SingleOrDefaultAsync(x => x.UserId == actor.UserId, cancellationToken);
        if (preference == null) { preference = new NotificationPreference { UserId = actor.UserId }; database.NotificationPreferences.Add(preference); }
        else Guard.Version(preference, request.Version ?? Guid.Empty);
        preference.Email = request.Email;
        preference.Push = request.Push;
        preference.Sms = request.Sms;
        preference.Marketing = request.Marketing;
        var policy = Guard.Text(request.PolicyVersion, "Phiên bản đồng ý", 80);
        database.Consents.Add(new Consent { UserId = actor.UserId, Purpose = "Marketing", PolicyVersion = policy, Granted = request.Marketing });
        database.Consents.Add(new Consent { UserId = actor.UserId, Purpose = "Push", PolicyVersion = policy, Granted = request.Push });
        operations.RecordAudit("NotificationPreferencesUpdated", preference);
        await database.SaveChangesAsync(cancellationToken);
        return preference;
    }

    public async Task<object> RegisterAsync(DeviceInput request, CancellationToken cancellationToken)
    {
        Guard.Against(request.Platform is not ("ios" or "android" or "web"), "INVALID_PLATFORM", "Nền tảng không hợp lệ.");
        var token = Guard.Text(request.Token, "Device token", 2000);
        var hash = tokens.Hash(token);
        var device = await database.DeviceRegistrations.SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (device == null) { device = new DeviceRegistration { TokenHash = hash }; database.DeviceRegistrations.Add(device); }
        device.UserId = actor.UserId;
        device.SessionId = actor.SessionId;
        device.Platform = request.Platform;
        device.ProtectedToken = cipher.Protect(token);
        device.Active = true;
        await database.SaveChangesAsync(cancellationToken);
        return new { device.Id, device.Platform, device.Active, device.Version };
    }

    public async Task RemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        var device = Guard.Found(await database.DeviceRegistrations.SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor.UserId, cancellationToken));
        device.Active = false;
        device.ProtectedToken = "";
        await database.SaveChangesAsync(cancellationToken);
    }
}
