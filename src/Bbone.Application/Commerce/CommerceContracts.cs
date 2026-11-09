namespace Bbone.Application;

public sealed record CartMergeItem(Guid ProductId, int Quantity);
public sealed record CheckoutRequest(string Recipient, string Phone, string Address, string Method, string? Coupon, long AcceptedTotal);
public sealed record Quote(long Subtotal, long Discount, long ShippingFee, long Total);
public sealed record PaymentWebhook(string EventId, Guid PaymentId, string ProviderReference, long Amount, string Currency, string Status);
public sealed record RefundWebhook(string EventId, Guid RefundId, string ProviderReference, long Amount, string Status);

public sealed record CancellationDecision(Guid Version, bool Approve, string Reason);
