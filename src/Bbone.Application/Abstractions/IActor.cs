namespace Bbone.Application;

public interface IActor
{
    Guid UserId { get; }

    Guid SessionId { get; }

    string Role { get; }

    string CorrelationId { get; }

    bool Is(params string[] roles);

    Task RequireClinicAsync(Guid clinicId, CancellationToken cancellationToken);
}
