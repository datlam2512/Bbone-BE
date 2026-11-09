using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json;
using Bbone.Domain;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

public sealed class ResendOptions
{
    public string ApiKey { get; set; } = "";
    public string From { get; set; } = "";
    public string ClientBaseUrl { get; set; } = "";
}

public sealed record TransactionalEmail(string Recipient, string Subject, string Text);

/// <summary>The fixed HTTPS endpoint cannot redirect bearer credentials to a configurable host.</summary>
public sealed class ResendEmailClient(HttpClient client, IOptions<ResendOptions> options)
{
    public async Task SendAsync(Guid messageId, TransactionalEmail email, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        Guard.Against(string.IsNullOrWhiteSpace(settings.ApiKey) || settings.ApiKey.Any(char.IsWhiteSpace)
            || !MailAddress.TryCreate(settings.From, out _), "EMAIL_NOT_CONFIGURED",
            "Cần cấu hình Resend API key và địa chỉ gửi đã xác minh.", 503);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Headers.Add("Idempotency-Key", "bbone-email-" + messageId.ToString("N"));
        request.Content = JsonContent.Create(new { from = settings.From, to = new[] { email.Recipient }, subject = email.Subject, text = email.Text });
        using var response = await client.SendAsync(request, cancellationToken);
        // Do not persist provider bodies: they can repeat recipients or verification links.
        Guard.Against(!response.IsSuccessStatusCode, response.StatusCode == HttpStatusCode.TooManyRequests
            ? "EMAIL_RATE_LIMITED" : "EMAIL_PROVIDER_REJECTED", "Nhà cung cấp chưa chấp nhận email. Yêu cầu sẽ được xử lý lại qua hàng đợi.", 503);
        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        Guard.Against(!payload.RootElement.TryGetProperty("id", out var id) || string.IsNullOrWhiteSpace(id.GetString()),
            "EMAIL_PROVIDER_INVALID_RESPONSE", "Nhà cung cấp chưa xác nhận tiếp nhận email.", 503);
    }
}
