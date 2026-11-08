using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.Extensions.Options;

namespace Bbone.Infrastructure.Integrations;

public sealed class PrescriptionSigningOptions
{
    public Dictionary<string, string> DoctorThumbprints { get; set; } = [];
}

/// <summary>Uses an explicitly mapped doctor's certificate; never creates a pretend signature.</summary>
public sealed class CertificatePrescriptionSigner(IOptions<PrescriptionSigningOptions> options) : IPrescriptionSigner
{
    public Task<SignedPrescription> SignAsync(Guid doctorId, byte[] payload, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Guard.Against(!options.Value.DoctorThumbprints.TryGetValue(doctorId.ToString(), out var thumbprint),
            "SIGNING_NOT_CONFIGURED", "Chưa cấu hình chứng thư của bác sĩ.", 503);
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly);
        var matches = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint!, validOnly: true);
        Guard.Against(matches.Count != 1 || !matches[0].HasPrivateKey, "CERTIFICATE_UNAVAILABLE", "Chứng thư không hợp lệ hoặc thiếu khóa ký.", 503);
        using var certificate = matches[0];
        using var key = certificate.GetRSAPrivateKey();
        Guard.Against(key == null, "UNSUPPORTED_SIGNING_KEY", "Chứng thư cần khóa RSA.", 503);
        var signature = key!.SignData(payload, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return Task.FromResult(new SignedPrescription(Convert.ToBase64String(signature), Convert.ToBase64String(certificate.RawData)));
    }
}
