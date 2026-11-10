using System.Text.Json;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

public static class IdentityEmailLinks
{
    public static string Create(string baseAddress, string purpose, string token, bool development)
    {
        var valid = Uri.TryCreate(baseAddress, UriKind.Absolute, out var uri) &&
            string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) &&
            (uri.Scheme == "https" || development && uri.Scheme == "http" && uri.IsLoopback);
        Guard.Against(!valid, "EMAIL_CLIENT_URL_INVALID", "Địa chỉ ứng dụng cần HTTPS; HTTP localhost chỉ dùng trong Development.", 503);
        var route = purpose switch { "Verify" => "xac-minh", "Reset" => "dat-lai-mat-khau", "ContactChange" => "confirm-contact", "Invite" => "accept-invitation", _ => throw new BusinessException("EMAIL_PURPOSE_INVALID", "Loại xác minh không hợp lệ.") };
        return baseAddress.TrimEnd('/') + "/" + route + "?token=" + Uri.EscapeDataString(token);
    }
}

/// <summary>Reads encrypted outbox payloads; consumed or expired tokens never leave the application.</summary>
public sealed class ResendMessageTransport(IBboneDb database, ISecretCipher cipher, ITokenIssuer tokens,
    ResendEmailClient client, IOptions<ResendOptions> options, IHostEnvironment environment, TimeProvider clock)
{
    public async Task SendAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var local = environment.IsDevelopment();
        TransactionalEmail email;
        if (message.Kind == "PaymentReceipt")
            email = await PaymentReceiptContent.CreateAsync(database, message, options.Value.ClientBaseUrl, cancellationToken, local);
        else if (message.Kind == "Identity")
        {
            using var payload = JsonDocument.Parse(cipher.Unprotect(message.Payload));
            var root = payload.RootElement;
            var userId = root.GetProperty("userId").GetGuid();
            var purpose = root.GetProperty("purpose").GetString()!;
            var token = root.GetProperty("token").GetString()!;
            var user = Guard.Found(await database.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId, cancellationToken));
            if (!user.Active || purpose == "Verify" && user.Verified) return;
            var hash = tokens.Hash(token);
            if (!await database.IdentityTokens.AnyAsync(x => x.UserId == userId && x.Purpose == purpose && x.TokenHash == hash && x.UsedAt == null && x.ExpiresAt > now, cancellationToken)) return;
            var link = IdentityEmailLinks.Create(options.Value.ClientBaseUrl, purpose, token, local);
            var subject = purpose switch { "Verify" => "Xác minh tài khoản BBONE của bạn", "Reset" => "Đặt lại mật khẩu BBONE", _ => "Lời mời tham gia BBONE" };
            email = new(user.Email, subject, "Xin chào " + user.Name + ",\n\nVui lòng mở liên kết sau để tiếp tục:\n" + link +
                "\n\nLiên kết chỉ dùng một lần và có thời hạn. Không chia sẻ liên kết này với người khác. Nếu bạn không yêu cầu thao tác, hãy bỏ qua email.\n\nBBONE");
        }
        else if (message.Kind == "ContactChange")
        {
            using var payload = JsonDocument.Parse(cipher.Unprotect(message.Payload));
            var change = Guard.Found(await database.ContactChanges.FindAsync([payload.RootElement.GetProperty("changeId").GetGuid()], cancellationToken));
            if (change.UsedAt != null || change.ExpiresAt <= now) return;
            Guard.Against(change.Kind != "Email", "EMAIL_PURPOSE_INVALID", "Đổi điện thoại cần nhà cung cấp SMS.");
            var link = IdentityEmailLinks.Create(options.Value.ClientBaseUrl, "ContactChange", payload.RootElement.GetProperty("token").GetString()!, local);
            email = new(change.Value, "Xác minh thay đổi email BBONE", "Xác nhận thay đổi email tại: " + link + "\nNếu không phải yêu cầu của bạn, hãy bỏ qua email này.");
        }
        else
        {
            Guard.Against(message.Kind != "Notification", "TRANSPORT_UNSUPPORTED", "Loại thông báo chưa được hỗ trợ.", 503);
            using var payload = JsonDocument.Parse(message.Payload);
            var userId = payload.RootElement.GetProperty("userId").GetGuid();
            var user = Guard.Found(await database.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Active, cancellationToken));
            if (!user.Verified) return;
            email = new(user.Email, "Bạn có thông báo mới trên BBONE", "Vui lòng đăng nhập BBONE để xem thông tin cập nhật trong tài khoản của bạn.");
        }
        await client.SendAsync(message.Id, email, cancellationToken);
    }
}

public sealed class EmailOptions { public string Provider { get; set; } = "Smtp"; }

public sealed class EmailMessageTransport(SmtpMessageTransport smtp, ResendMessageTransport resend, IOptions<EmailOptions> options)
{
    public Task SendAsync(OutboxMessage message, CancellationToken cancellationToken) => options.Value.Provider switch
    {
        "Resend" => resend.SendAsync(message, cancellationToken),
        "Smtp" => smtp.SendAsync(message, cancellationToken),
        _ => throw new BusinessException("EMAIL_NOT_CONFIGURED", "Chưa chọn nhà cung cấp email hợp lệ.", 503)
    };
}
