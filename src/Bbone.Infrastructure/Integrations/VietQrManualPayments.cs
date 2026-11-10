using System.Globalization;
using System.Text.RegularExpressions;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;
public sealed class VietQrManualOptions
{
    public string BankCode { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string AccountName { get; set; } = "";
    public string Template { get; set; } = "qr_only";
}
/// <summary>Real receive-only QR. No bank callback or outbound transfer capability is implied.</summary>
public sealed class VietQrManualPayments(IOptions<VietQrManualOptions> options) : IExternalPayments, IBankTransferDetails
{
    public string Name => "VietQrManual";
    public BankBeneficiary Beneficiary => new(options.Value.BankCode, options.Value.AccountNumber, options.Value.AccountName);
    public bool Available => Regex.IsMatch(options.Value.BankCode, "^[A-Za-z0-9]{3,12}$") &&
        Regex.IsMatch(options.Value.AccountNumber, "^[A-Za-z0-9]{3,19}$") && !string.IsNullOrWhiteSpace(options.Value.AccountName);
    public Task<(string Reference, string Url)> CreateAsync(Guid paymentId, long amount, CancellationToken cancellationToken)
    {
        Guard.Against(!Available, "BANK_ACCOUNT_NOT_CONFIGURED", "Chưa cấu hình tài khoản nhận tiền.", 503);
        Guard.Money(amount);
        Guard.Against(amount <= 0 || amount > 9999999999999, "INVALID_AMOUNT", "Số tiền QR không hợp lệ.");
        var template = Guard.Text(options.Value.Template, "VietQR template", 80);
        Guard.Against(!Regex.IsMatch(template, "^[A-Za-z0-9_-]+$"), "INVALID_TEMPLATE", "Template VietQR không hợp lệ.");
        var reference = "BB" + paymentId.ToString("N").ToUpperInvariant();
        var beneficiary = Beneficiary;
        var url = $"https://img.vietqr.io/image/{beneficiary.BankCode}-{beneficiary.AccountNumber}-{template}.svg?amount={amount.ToString(CultureInfo.InvariantCulture)}&addInfo={reference}&accountName={Uri.EscapeDataString(beneficiary.AccountName)}";
        return Task.FromResult((reference, url));
    }
    public Task<string> RefundAsync(Guid refundId, string paymentReference, long amount, CancellationToken cancellationToken) =>
        throw new BusinessException("MANUAL_REFUND_REQUIRED", "Chưa có API chuyển tiền. Tài chính cần chuyển khoản thực tế và ghi nhận chứng từ.", 503);
}
