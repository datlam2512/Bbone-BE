namespace Bbone.Application;
public sealed record BankBeneficiary(string BankCode, string AccountNumber, string AccountName);
public interface IBankTransferDetails { BankBeneficiary Beneficiary { get; } }
public sealed record ConfirmBankPayment(Guid Version, long Amount, string BankTransactionId, DateTime ReceivedAt);
public sealed record RefundDestinationInput(Guid Version, string BankCode, string AccountNumber, string AccountName);
