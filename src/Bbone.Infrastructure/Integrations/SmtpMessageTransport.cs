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

        var route = purpose == "Verify" ? "verify-email" : "reset-password";
        var url = o.ClientBaseUrl.TrimEnd('/') + "/" + route + "?token=" + Uri.EscapeDataString(token);
        using var mail = new MailMessage(o.From, user.Email)
        {
            Subject = purpose == "Verify" ? "BBONE xác minh tài khoản" : "BBONE khôi phục mật khẩu",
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
