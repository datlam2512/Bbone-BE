using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class AccountSecurityService(IBboneDb database, IActor actor, IPasswordService passwords,
    ITokenIssuer tokens, ISecretCipher cipher, ITotp totp, ApplicationOperations operations, TimeProvider clock)
{
    private async Task<User> VerifyAsync(string password, string? code, CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        var now = clock.GetUtcNow();
        Guard.Against(user.LockedUntil > now.UtcDateTime, "INVALID_CREDENTIALS", "Thông tin xác thực không hợp lệ.", 401);
        var requiresMfa = user.Role == Roles.Customer && actor.Role == Roles.Customer && user.MfaEnabled;
        var valid = passwords.Verify(user, password) && (!requiresMfa ||
            (code != null && totp.Verify(cipher.Unprotect(user.MfaSecret), code, now)));
        if (!valid)
        {
            user.FailedLogins++;
            if (user.FailedLogins >= 5) user.LockedUntil = now.UtcDateTime.AddMinutes(15);
            await database.SaveChangesAsync(cancellationToken);
            throw new BusinessException("INVALID_CREDENTIALS", "Thông tin xác thực không hợp lệ.", 401);
        }
        user.FailedLogins = 0;
        return user;
    }

    public async Task<object> ChangeContactAsync(ContactChangeInput request, CancellationToken cancellationToken)
    {
        var user = await VerifyAsync(request.Password, request.TotpCode, cancellationToken);
        Guard.Against(request.Kind is not ("Email" or "Phone"), "INVALID_KIND", "Loại liên hệ không hợp lệ.");
        var value = Guard.Text(request.Value, "Liên hệ", 254);
        if (request.Kind == "Email")
        {
            value = value.ToLowerInvariant();
            Guard.Against(!MailAddress.TryCreate(value, out var address) || address.Address != value, "INVALID_EMAIL", "Email không hợp lệ.");
            Guard.Against(await database.Users.AnyAsync(x => x.Email == value, cancellationToken), "CONTACT_UNAVAILABLE", "Liên hệ đã được sử dụng.", 409);
        }
        else
        {
            Guard.Against(!Regex.IsMatch(value, "^\\+[1-9][0-9]{7,14}$"), "INVALID_PHONE", "Điện thoại cần mã quốc gia, ví dụ +84...");
            Guard.Against(await database.Users.AnyAsync(x => x.Phone == value, cancellationToken), "CONTACT_UNAVAILABLE", "Liên hệ đã được sử dụng.", 409);
        }
        var now = clock.GetUtcNow().UtcDateTime;
        Guard.Against(await database.ContactChanges.AnyAsync(x => x.UserId == user.Id && x.CreatedAt > now.AddMinutes(-1), cancellationToken),
            "TOO_MANY_REQUESTS", "Vui lòng chờ trước khi gửi lại.", 429);
        foreach (var prior in await database.ContactChanges.Where(x => x.UserId == user.Id && x.UsedAt == null).ToListAsync(cancellationToken))
            prior.UsedAt = now;
        var token = tokens.RandomToken();
        var change = new ContactChange { UserId = user.Id, Kind = request.Kind, Value = value, TokenHash = tokens.Hash(token), ExpiresAt = now.AddMinutes(15) };
        database.ContactChanges.Add(change);
        database.OutboxMessages.Add(new OutboxMessage
        {
            Kind = "ContactChange",
            Payload = cipher.Protect(JsonSerializer.Serialize(new { changeId = change.Id, token }))
        });
        operations.RecordAudit("ContactChangeRequested", change);
        await database.SaveChangesAsync(cancellationToken);
        return new { change.Id, change.Kind, change.ExpiresAt, status = "PendingVerification" };
    }

    public async Task ConfirmAsync(ContactConfirmInput request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var hash = tokens.Hash(Guard.Text(request.Token, "Mã xác minh", 1000));
        var change = Guard.Found(await database.ContactChanges.SingleOrDefaultAsync(x => x.TokenHash == hash && x.UserId == actor.UserId, cancellationToken));
        var now = clock.GetUtcNow().UtcDateTime;
        Guard.Against(change.UsedAt != null || change.ExpiresAt <= now, "TOKEN_EXPIRED", "Mã xác minh hết hạn hoặc đã dùng.", 409);
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        if (change.Kind == "Email")
        {
            Guard.Against(await database.Users.AnyAsync(x => x.Id != user.Id && x.Email == change.Value, cancellationToken), "CONTACT_UNAVAILABLE", "Liên hệ đã được sử dụng.", 409);
            user.Email = change.Value;
            user.Verified = true;
        }
        else
        {
            Guard.Against(await database.Users.AnyAsync(x => x.Id != user.Id && x.Phone == change.Value, cancellationToken), "CONTACT_UNAVAILABLE", "Liên hệ đã được sử dụng.", 409);
            user.Phone = change.Value;
            user.PhoneVerified = true;
        }
        change.UsedAt = now;
        foreach (var session in await database.Sessions.Where(x => x.UserId == user.Id && x.RevokedAt == null).ToListAsync(cancellationToken))
            session.RevokedAt = now;
        operations.RecordAudit("ContactChanged", change);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<SelfReportedHealth?> SelfHealthAsync(CancellationToken cancellationToken) =>
        database.SelfReportedHealthRecords.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == actor.UserId, cancellationToken);

    public async Task<SelfReportedHealth> SaveHealthAsync(SelfHealthInput request, CancellationToken cancellationToken)
    {
        var health = await database.SelfReportedHealthRecords.SingleOrDefaultAsync(x => x.UserId == actor.UserId, cancellationToken);
        if (health == null) { health = new SelfReportedHealth { UserId = actor.UserId }; database.SelfReportedHealthRecords.Add(health); }
        else Guard.Version(health, request.Version ?? Guid.Empty);
        health.Allergies = Guard.Text(request.Allergies, "Dị ứng", 2000, false);
        health.Conditions = Guard.Text(request.Conditions, "Tình trạng tự khai", 2000, false);
        health.Medications = Guard.Text(request.Medications, "Thuốc đang dùng", 2000, false);
        health.Note = Guard.Text(request.Note, "Ghi chú", 2000, false);
        operations.RecordAudit("SelfReportedHealthUpdated", health);
        await database.SaveChangesAsync(cancellationToken);
        return health;
    }

    public async Task<object> ExportAsync(Reauthentication request, CancellationToken cancellationToken)
    {
        var user = await VerifyAsync(request.Password, request.TotpCode, cancellationToken);
        var volume = await database.Orders.CountAsync(x => x.UserId == user.Id, cancellationToken) +
            await database.Appointments.CountAsync(x => x.UserId == user.Id, cancellationToken) +
            await database.SymptomCheckRecords.CountAsync(x => x.UserId == user.Id, cancellationToken) +
            await database.ScreeningResults.CountAsync(x => x.UserId == user.Id, cancellationToken) +
            await database.Notifications.CountAsync(x => x.UserId == user.Id, cancellationToken);
        Guard.Against(volume > 10000, "EXPORT_TOO_LARGE", "Dữ liệu lớn; tạo yêu cầu xuất dữ liệu để bộ phận phụ trách xử lý.", 413);
        var appointments = await database.Appointments.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken);
        var orders = await database.Orders.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken);
        var orderIds = orders.Select(x => x.Id).ToArray();
        var encounterIds = database.Encounters.Where(x => x.PatientId == user.Id).Select(x => x.Id);
        operations.RecordAudit("PersonalDataExported", user);
        await database.SaveChangesAsync(cancellationToken);
        return new
        {
            exportedAt = clock.GetUtcNow(), profile = IdentityService.View(user),
            addresses = await database.Addresses.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            consents = await database.Consents.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            selfReported = await SelfHealthAsync(cancellationToken), appointments, orders,
            orderLines = await database.OrderLines.AsNoTracking().Where(x => orderIds.Contains(x.OrderId)).ToListAsync(cancellationToken),
            symptomChecks = await database.SymptomCheckRecords.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            screening = await database.ScreeningResults.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            clinicalRecords = await database.ClinicalRecords.AsNoTracking().Where(x => encounterIds.Contains(x.EncounterId) && x.PublishedToPatient && x.SignedAt != null).ToListAsync(cancellationToken),
            payments = await database.Payments.AsNoTracking().Where(x => orderIds.Contains(x.OrderId)).ToListAsync(cancellationToken),
            refunds = await (from refund in database.Refunds.AsNoTracking() join payment in database.Payments on refund.PaymentId equals payment.Id
                where orderIds.Contains(payment.OrderId) select refund).ToListAsync(cancellationToken),
            returns = await database.ReturnRequests.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            shipments = await database.Shipments.AsNoTracking().Where(x => orderIds.Contains(x.OrderId)).ToListAsync(cancellationToken),
            prescriptions = await database.Prescriptions.AsNoTracking().Where(x => x.PatientId == user.Id && x.SignedAt != null && x.PublishedToPatient).ToListAsync(cancellationToken),
            notifications = await database.Notifications.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            notificationPreferences = await database.NotificationPreferences.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id, cancellationToken),
            devices = await database.DeviceRegistrations.AsNoTracking().Where(x => x.UserId == user.Id)
                .Select(x => new { x.Id, x.Platform, x.Active, x.CreatedAt }).ToListAsync(cancellationToken),
            sessions = await database.Sessions.AsNoTracking().Where(x => x.UserId == user.Id)
                .Select(x => new { x.Id, x.CreatedAt, x.ExpiresAt, x.RevokedAt }).ToListAsync(cancellationToken),
            attachments = await database.PrivateAttachments.AsNoTracking().Where(x => x.OwnerId == user.Id)
                .Select(x => new { x.Id, x.FileName, x.ContentType, x.Length, x.Sha256, x.ScannedAt }).ToListAsync(cancellationToken),
            requests = await database.DataRequests.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            favorites = await database.Favorites.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken),
            reviews = await database.Reviews.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync(cancellationToken)
        };
    }

    public async Task<object> CloseAsync(CloseAccountInput request, CancellationToken cancellationToken)
    {
        var user = await VerifyAsync(request.Password, request.TotpCode, cancellationToken);
        Guard.Against(user.Role != Roles.Customer, "STAFF_ACCOUNT", "Tài khoản nội bộ cần quản trị xử lý.", 409);
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        Guard.Against(await (from refund in database.Refunds
            join payment in database.Payments on refund.PaymentId equals payment.Id
            join order in database.Orders on payment.OrderId equals order.Id
            where order.UserId == user.Id && refund.Status != RefundStatus.Succeeded && refund.Status != RefundStatus.Rejected
            select refund.Id).AnyAsync(cancellationToken), "OPEN_REFUND", "Cần xử lý hoàn tiền còn mở trước khi đóng tài khoản.", 409);
        Guard.Against(await database.Orders.AnyAsync(x => x.UserId == user.Id && x.Status != OrderStatus.Cancelled && x.Status != OrderStatus.Completed, cancellationToken) ||
            await database.Appointments.AnyAsync(x => x.UserId == user.Id && (x.Status == AppointmentStatus.Confirmed || x.Status == AppointmentStatus.CheckedIn || x.Status == AppointmentStatus.InProgress), cancellationToken) ||
            await database.ReturnRequests.AnyAsync(x => x.UserId == user.Id && x.Status != "Rejected" && x.Status != "Received", cancellationToken),
            "OPEN_OBLIGATIONS", "Cần xử lý lịch, đơn và yêu cầu trả đang mở trước.", 409);
        var now = clock.GetUtcNow().UtcDateTime;
        user.Active = false;
        foreach (var session in await database.Sessions.Where(x => x.UserId == user.Id && x.RevokedAt == null).ToListAsync(cancellationToken)) session.RevokedAt = now;
        foreach (var device in await database.DeviceRegistrations.Where(x => x.UserId == user.Id && x.Active).ToListAsync(cancellationToken)) device.Active = false;
        database.Consents.Add(new Consent { UserId = user.Id, Purpose = "Marketing", Granted = false, PolicyVersion = "account-closure" });
        var dataRequest = new DataRequest { UserId = user.Id, Kind = "Erasure", Status = "Requested",
            Note = Guard.Text(request.Reason, "Lý do", 1000) };
        database.DataRequests.Add(dataRequest);
        operations.RecordAudit("AccountClosedErasurePending", user);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new { status = "AccountClosed", erasureRequestId = dataRequest.Id, note = "Xóa dữ liệu theo chính sách lưu trữ được phê duyệt, không xóa lịch sử giao dịch tự động." };
    }
}




