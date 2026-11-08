namespace Bbone.Application;

public sealed record SignedPrescription(string Signature, string Certificate);
public interface IPrescriptionSigner
{
    Task<SignedPrescription> SignAsync(Guid doctorId, byte[] payload, CancellationToken cancellationToken);
}
