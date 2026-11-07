namespace Bbone.Application;

public interface IExternalPayments
{
    string Name { get; }

    bool Available { get; }

    Task<(string Reference, string Url)> CreateAsync(Guid paymentId, long amount, CancellationToken cancellationToken);

    Task<string> RefundAsync(Guid refundId, string paymentReference, long amount, CancellationToken cancellationToken);
}
