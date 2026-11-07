using System.Security.Cryptography;
using System.Text;
using Bbone.Domain;

namespace Bbone.Api;

public sealed class WebhookFilter(IConfiguration config) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var group = httpContext.Request.Path.Value?.EndsWith("/carrier", StringComparison.Ordinal) == true ? "Carrier" : "Payments";
        var secret = config[$"Webhooks:{group}:Secret"];
        Guard.Against(string.IsNullOrEmpty(secret) || Encoding.UTF8.GetByteCount(secret) < 32, "WEBHOOK_DISABLED", "Webhook chưa được cấu hình.", 503);
        var ts = httpContext.Request.Headers["X-Webhook-Timestamp"].ToString();
        var signature = httpContext.Request.Headers["X-Webhook-Signature"].ToString();
        Guard.Against(
            !long.TryParse(ts, out var seconds) || seconds < DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 300
            || seconds > DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 300,
            "INVALID_SIGNATURE",
            "Chữ ký không hợp lệ.",
            401
        );
        byte[] received;
        try
        {
            received = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            throw new BusinessException("INVALID_SIGNATURE", "Chữ ký không hợp lệ.", 401);
        }

        var body = httpContext.Items["WebhookBody"] as string ?? "";
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret!), Encoding.UTF8.GetBytes(ts + "\n" + body));
        Guard.Against(!CryptographicOperations.FixedTimeEquals(expected, received), "INVALID_SIGNATURE", "Chữ ký không hợp lệ.", 401);
        return await next(context);
    }
}
