using System.Text.Json;
using System.Text.RegularExpressions;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
namespace Bbone.Application;

public sealed class RefundDestinationService(IBboneDb database, IActor actor, ISecretCipher cipher, ApplicationOperations operations, TimeProvider clock)
{
    async Task<(Refund Refund, Payment Payment, Order Order)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var refund = Guard.Found(await database.Refunds.FindAsync([id], cancellationToken));
        var payment = Guard.Found(await database.Payments.FindAsync([refund.PaymentId], cancellationToken));
        var order = Guard.Found(await database.Orders.FindAsync([payment.OrderId], cancellationToken));
        Guard.Against(order.UserId != actor.UserId && !actor.Is(Roles.Admin, Roles.Finance), "NOT_FOUND", "Không tìm thấy yêu cầu hoàn tiền.", 404);
        return (refund, payment, order);
    }
    public async Task<object> DetailAsync(Guid id, CancellationToken cancellationToken)
    {
        Guard.Against(!actor.Is(Roles.Admin, Roles.Finance), "FORBIDDEN", "Cần quyền tài chính.", 403);
        var (refund, payment, order) = await LoadAsync(id, cancellationToken);
        return new { refund, payment, orderCode = order.Code, orderId = order.Id, destination = await GetAsync(id, cancellationToken) };
    }
    public async Task<object?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var (refund, _, _) = await LoadAsync(id, cancellationToken);
        return refund.DestinationEncrypted.Length == 0 ? null : JsonSerializer.Deserialize<BankBeneficiary>(cipher.Unprotect(refund.DestinationEncrypted));
    }
    public async Task<Refund> SaveAsync(Guid id, RefundDestinationInput request, CancellationToken cancellationToken)
    {
        var (refund, payment, order) = await LoadAsync(id, cancellationToken);
        Guard.Against(order.UserId != actor.UserId, "FORBIDDEN", "Chỉ khách hàng cung cấp tài khoản nhận hoàn.", 403);
        Guard.Version(refund, request.Version);
        Guard.Against(refund.Status != RefundStatus.Requested || payment.Provider != "VietQrManual", "DESTINATION_LOCKED", "Thông tin đã khóa hoặc không áp dụng cho phương thức này.", 409);
        var bank = Guard.Text(request.BankCode, "Ngân hàng", 12).ToUpperInvariant();
        var number = Guard.Text(request.AccountNumber, "Số tài khoản", 19);
        var name = Guard.Text(request.AccountName, "Tên chủ tài khoản", 100).ToUpperInvariant();
        Guard.Against(!Regex.IsMatch(bank, "^[A-Z0-9]{3,12}$") || !Regex.IsMatch(number, "^[A-Za-z0-9]{3,19}$"), "INVALID_BANK_ACCOUNT", "Mã ngân hàng hoặc số tài khoản không hợp lệ.");
        refund.DestinationEncrypted = cipher.Protect(JsonSerializer.Serialize(new BankBeneficiary(bank, number, name)));
        refund.DestinationSubmittedAt = clock.GetUtcNow().UtcDateTime;
        operations.RecordAudit("RefundDestinationProvided", refund); // No bank account in audit payload.
        await database.SaveChangesAsync(cancellationToken);
        return refund;
    }
    public async Task<Refund> StartAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        Guard.Against(!actor.Is(Roles.Admin, Roles.Finance), "FORBIDDEN", "Cần quyền tài chính.", 403);
        var (refund, payment, order) = await LoadAsync(id, cancellationToken);
        Guard.Version(refund, version);
        Guard.Against(order.Status != OrderStatus.Cancelled && !await database.ReturnRequests.AnyAsync(x => x.RefundId == id && x.Status == "Received", cancellationToken), "REFUND_NOT_ELIGIBLE", "Cần đơn đã hủy hoặc yêu cầu trả hàng đã kiểm nhận.", 409);
        Guard.Against(order.UserId == actor.UserId, "SEPARATION_OF_DUTIES", "Không tự xử lý hoàn tiền của mình.", 403);
        Guard.Against(payment.Provider != "VietQrManual" || refund.Status != RefundStatus.Requested || refund.DestinationEncrypted.Length == 0,
            "REFUND_NOT_READY", "Cần yêu cầu chờ xử lý và tài khoản nhận hoàn của khách.", 409);
        Guard.Against(payment.Status is not (PaymentStatus.Paid or PaymentStatus.PartiallyRefunded), "NOT_PAID", "Chưa có tiền đã thu để hoàn.", 409);
        refund.Status = RefundStatus.Processing;
        refund.ApprovedBy = actor.UserId;
        operations.RecordAudit("ManualRefundStarted", refund);
        await database.SaveChangesAsync(cancellationToken);
        return refund;
    }
}
