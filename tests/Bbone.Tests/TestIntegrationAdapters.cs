using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Bbone.Application;
using Bbone.Domain;

namespace Bbone.Tests;

// These adapters exist only in the test assembly and cannot be selected through application configuration.
public sealed class TestExternalIdentityVerifier : IExternalIdentityVerifier
{
    public bool Available(string provider) => provider is "google" or "apple";
    public Task<ExternalIdentityClaims> VerifyAsync(string provider, string idToken, string expectedNonce, CancellationToken cancellationToken)
    {
        var parts = idToken.Split('|');
        Guard.Against(parts.Length != 3 || parts[2] != expectedNonce, "INVALID_NONCE", "Invalid test nonce.", 401);
        return Task.FromResult(new ExternalIdentityClaims(parts[0], parts[1], true, "External test user"));
    }
}
public sealed class TestPrescriptionSigner : IPrescriptionSigner, IDisposable
{
    private readonly RSA key = RSA.Create(2048);
    public Task<SignedPrescription> SignAsync(Guid doctorId, byte[] payload, CancellationToken cancellationToken)
    {
        var request = new CertificateRequest("CN=BBONE TEST ONLY", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return Task.FromResult(new SignedPrescription(Convert.ToBase64String(key.SignData(payload, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)),
            Convert.ToBase64String(certificate.RawData)));
    }
    public void Dispose() => key.Dispose();
}
public sealed class TestFileScanner : IFileScanner
{
    public Task ScanAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        Guard.Against(Encoding.UTF8.GetString(bytes).Contains("EICAR", StringComparison.Ordinal), "FILE_INFECTED", "Rejected test file.", 422);
        return Task.CompletedTask;
    }
}
