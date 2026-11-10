using System.Net;
using System.Net.Mail;
using System.Text.Json;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

public sealed class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
    public string ClientBaseUrl { get; set; } = "";
    public bool Enabled { get; set; }
}

public sealed class SmtpMessageTransport(IBboneDb db, ISecretCipher cipher, IOptions<SmtpOptions> config) : IMessageTransport
{
    public async Task SendAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var o = config.Value;
        Guard.Against(
            !o.Enabled || o.Host.Length == 0 || o.From.Length == 0
            || !Uri.TryCreate(o.ClientBaseUrl, UriKind.Absolute, out var baseUrl)
            || baseUrl.Scheme != "https",
            "SMTP_NOT_CONFIGURED",
            "SMTP và địa chỉ ứng dụng HTTPS chưa được cấu hình.",
            503
        );
        if (message.Kind == "PaymentReceipt")
        {
            var receipt = await PaymentReceiptContent.CreateAsync(db, message, o.ClientBaseUrl, cancellationToken);
            using var receiptMail = new MailMessage(o.From, receipt.Recipient) { Subject = receipt.Subject, Body = receipt.Text, IsBodyHtml = false };
            using var receiptSmtp = new SmtpClient(o.Host, o.Port) { EnableSsl = true, Credentials = new NetworkCredential(o.Username, o.Password), Timeout = 15000 };
            await receiptSmtp.SendMailAsync(receiptMail, cancellationToken);
            return;
        }
        if (message.Kind is "Notification" or "ContactChange")
        {
            string recipient;
            string body;
            if (message.Kind == "ContactChange")
            {
                using var contactPayload = JsonDocument.Parse(cipher.Unprotect(message.Payload));
                var change = Guard.Found(await db.ContactChanges.FindAsync([contactPayload.RootElement.GetProperty("changeId").GetGuid()], cancellationToken));
                if (change.UsedAt != null || change.ExpiresAt <= DateTime.UtcNow) return;
                Guard.Against(change.Kind != "Email", "SMS_NOT_CONFIGURED", "Đổi điện thoại cần adapter SMS.", 503);
                recipient = change.Value;
                body = "Xac minh thay email BBONE: " + o.ClientBaseUrl.TrimEnd('/') + "/confirm-contact?token=" +
                    Uri.EscapeDataString(contactPayload.RootElement.GetProperty("token").GetString()!);
            }
            else
            {
                using var notificationPayload = JsonDocument.Parse(message.Payload);
                var userId = notificationPayload.RootElement.GetProperty("userId").GetGuid();
                var notificationUser = Guard.Found(await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Active, cancellationToken));
                recipient = notificationUser.Email;
                body = "Ban co cap nhat moi tren BBONE. Vui long dang nhap: " + o.ClientBaseUrl.TrimEnd('/') + "/notifications";
            }
            using var notificationMail = new MailMessage(o.From, recipient) { Subject = "BBONE notification", Body = body, IsBodyHtml = false };
            using var notificationSmtp = new SmtpClient(o.Host, o.Port) { EnableSsl = true, UseDefaultCredentials = false,
                Credentials = new NetworkCredential(o.Username, o.Password), Timeout = 15000 };
            await notificationSmtp.SendMailAsync(notificationMail, cancellationToken);
            return;
        }
        Guard.Against(message.Kind != "Identity", "TRANSPORT_UNSUPPORTED", "Thông báo này cần adapter tương ứng.", 503);
        using var payload = JsonDocument.Parse(cipher.Unprotect(message.Payload));
        var root = payload.RootElement;
        var user = Guard.Found(await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == root.GetProperty("userId").GetGuid(), cancellationToken));
        var purpose = root.GetProperty("purpose").GetString();
        var token = root.GetProperty("token").GetString()!;
        if (purpose == "Verify" && user.Verified)
        {
            return;
        }

        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
        var valid = await db.IdentityTokens.AnyAsync(x => x.TokenHash == hash && x.UsedAt == null && x.ExpiresAt > DateTime.UtcNow, cancellationToken);
        if (!valid)
        {
            return;
        }

        var route = purpose switch { "Verify" => "verify-email", "Invite" => "accept-invitation", _ => "reset-password" };
        var url = o.ClientBaseUrl.TrimEnd('/') + "/" + route + "?token=" + Uri.EscapeDataString(token);
        using var mail = new MailMessage(o.From, user.Email)
        {
            Subject = purpose switch { "Verify" => "BBONE xác minh tài khoản", "Invite" => "BBONE lời mời nhân viên", _ => "BBONE khôi phục mật khẩu" },
            Body = "Vui lòng mở liên kết để tiếp tục: " + url + "\nKhông chia sẻ liên kết này. Nếu bạn không yêu cầu thao tác, hãy bỏ qua email.",
            IsBodyHtml = false
        };
        using var smtp = new SmtpClient(o.Host, o.Port)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(o.Username, o.Password),
            Timeout = 15000
        };
        await smtp.SendMailAsync(mail, cancellationToken);
    }
}


