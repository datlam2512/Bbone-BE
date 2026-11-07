using Bbone.Application;
using Bbone.Domain;
using QRCoder;
using System.Xml.Linq;

namespace Bbone.Infrastructure.Integrations;
/// <summary>Inert local QR simulation. No bank account, VietQR API call, or real transfer.</summary>
public sealed class VietQrSimulation : IExternalPayments
{
    public string Name => "VietQrSimulation";
    public bool Available => true;

    public Task<(string Reference, string Url)> CreateAsync(Guid paymentId, long amount, CancellationToken cancellationToken)
    {
        Guard.Money(amount);
        return Task.FromResult(("SIM" + paymentId.ToString("N").ToUpperInvariant(), $"/api/v1/simulation/payments/{paymentId}/qr.svg"));
    }

    public Task<string> RefundAsync(Guid refundId, string paymentReference, long amount, CancellationToken cancellationToken) => Task.FromResult("SIMREF" + refundId.ToString("N").ToUpperInvariant());

    public static string QrImage(Guid paymentId, long amount)
    {
        var inertPayload = $"BBONE SIMULATION ONLY|PAYMENT {paymentId:N}|AMOUNT {amount} VND|NOT A BANK TRANSFER";
        using var data = QRCodeGenerator.GenerateQrCode(inertPayload, QRCodeGenerator.ECCLevel.Q);
        using var renderer = new SvgQRCode(data);
        var qr = XElement.Parse(renderer.GetGraphic(8));
        qr.SetAttributeValue("x", "40");
        qr.SetAttributeValue("y", "110");
        qr.SetAttributeValue("width", "460");
        qr.SetAttributeValue("height", "460");
        return "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"540\" height=\"660\" viewBox=\"0 0 540 660\"><rect width=\"540\" height=\"660\" fill=\"white\"/><text x=\"270\" y=\"40\" font-family=\"Arial\" font-size=\"24\" text-anchor=\"middle\" fill=\"#005FE8\">BBONE VIETQR SIMULATION</text><text x=\"270\" y=\"75\" font-family=\"Arial\" font-size=\"17\" text-anchor=\"middle\" fill=\"#B91C1C\">MO PHONG - KHONG CHUYEN TIEN</text>" + qr + "<text x=\"270\" y=\"605\" font-family=\"Arial\" font-size=\"22\" text-anchor=\"middle\">" + amount + " VND (MO PHONG)</text><text x=\"270\" y=\"635\" font-family=\"Arial\" font-size=\"13\" text-anchor=\"middle\">QR KHONG CHUA TAI KHOAN NGAN HANG</text></svg>";
    }
}
