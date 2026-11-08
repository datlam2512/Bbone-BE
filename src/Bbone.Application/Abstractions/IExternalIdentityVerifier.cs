namespace Bbone.Application;

public sealed record ExternalIdentityClaims(string Subject, string? Email, bool EmailVerified, string Name);
public interface IExternalIdentityVerifier
{
    bool Available(string provider);
    Task<ExternalIdentityClaims> VerifyAsync(string provider, string idToken, string expectedNonce, CancellationToken cancellationToken);
}
