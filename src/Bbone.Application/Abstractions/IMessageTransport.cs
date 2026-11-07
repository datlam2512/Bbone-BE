using Bbone.Domain;

namespace Bbone.Application;

public interface IMessageTransport
{
    Task SendAsync(OutboxMessage message, CancellationToken cancellationToken);
}
