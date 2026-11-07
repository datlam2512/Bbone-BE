using Bbone.Application;
using Bbone.Domain;

namespace Bbone.Infrastructure.Integrations;
// No fabricated provider success. Replace these adapters after D05/D06 approval.
public sealed class DisabledPayments : IExternalPayments
{
    public string Name => "Disabled";
    public bool Available => false;

    public Task<(string Reference, string Url)> CreateAsync(Guid paymentId, long amount, CancellationToken cancellationToken) => throw new BusinessException("PROVIDER_NOT_CONFIGURED", "Chưa cấu hình nhà cung cấp thanh toán.", 503);

    public Task<string> RefundAsync(Guid refundId, string paymentReference, long amount, CancellationToken cancellationToken) => throw new BusinessException("PROVIDER_NOT_CONFIGURED", "Chưa cấu hình nhà cung cấp hoàn tiền.", 503);
}

public sealed class DisabledMessageTransport : IMessageTransport
{
    public Task SendAsync(OutboxMessage message, CancellationToken cancellationToken) => throw new BusinessException("MESSAGE_TRANSPORT_NOT_CONFIGURED", "Chưa cấu hình email SMS push.", 503);
}
