using System.Globalization;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
namespace Bbone.Infrastructure.Integrations;

public static class PaymentReceiptContent
{
    public static async Task<TransactionalEmail> CreateAsync(IBboneDb db, OutboxMessage message, string baseUrl, CancellationToken cancellationToken, bool allowLocal = false)
    {
        Guard.Against(!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
            !(uri.Scheme == "https" || allowLocal && uri.Scheme == "http" && uri.IsLoopback), "EMAIL_CLIENT_URL_INVALID", "Cần địa chỉ ứng dụng HTTPS; HTTP localhost chỉ dùng khi phát triển.", 503);
        var payment = Guard.Found(await db.Payments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Guid.Parse(message.Payload), cancellationToken));
        Guard.Against(payment.PaidAt == null, "RECEIPT_NOT_PAID", "Giao dịch chưa được xác nhận tiền vào.", 409);
        var order = Guard.Found(await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == payment.OrderId, cancellationToken));
        var user = Guard.Found(await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == order.UserId, cancellationToken));
        Guard.Against(!user.Verified || !user.Active, "EMAIL_RECIPIENT_UNVERIFIED", "Email nhận chưa được xác minh hoặc tài khoản đã dừng.", 409);
        var simulation = payment.IsSimulation ? "[MÔ PHỎNG] " : "";
        var amount = payment.Amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
        return new(user.Email, simulation + "BBONE đã ghi nhận thanh toán — " + order.Code,
            $"Xin chào {user.Name},\n\nBBONE đã ghi nhận thanh toán {amount} VND cho đơn {order.Code}.\nMã giao dịch: {payment.ProviderReference}\n" +
            "Đã thanh toán chưa đồng nghĩa người bán đã xác nhận đơn. Xem trạng thái đơn và hoàn tiền tại:\n" + baseUrl.TrimEnd('/') + "/tai-khoan/don-hang/" + order.Id +
            (payment.IsSimulation ? "\nĐây là giao dịch mô phỏng, không thu tiền thật." : "") + "\n\nBBONE");
    }
}
