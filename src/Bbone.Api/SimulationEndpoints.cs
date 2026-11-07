using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Integrations;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api;

public sealed record SimulatePaymentRequest(bool Success);
public static class SimulationEndpoints
{
    public static void MapSimulation(this WebApplication app)
    {
        var sim = app.MapGroup("/api/v1/simulation").WithTags("Development only simulation").RequireAuthorization();

        sim.MapGet(
            "/payments/{id:guid}/qr.svg",
            async (Guid id, IBboneDb database, IActor actor, CancellationToken cancellationToken) =>
            {
                var payment = Guard.Found(await database.Payments.AsNoTracking().SingleOrDefaultAsync(payment => payment.Id == id && payment.IsSimulation, cancellationToken));
                var order = Guard.Found(await database.Orders.AsNoTracking().SingleOrDefaultAsync(order => order.Id == payment.OrderId && order.UserId == actor.UserId, cancellationToken));
                return Results.Content(VietQrSimulation.QrImage(payment.Id, order.Total), "image/svg+xml; charset=utf-8");
            }
        );

        sim.MapPost(
            "/payments/{id:guid}/settle",
            async (
                Guid id,
                SimulatePaymentRequest request,
                IBboneDb database,
                IActor actor,
                CommerceService service,
                CancellationToken cancellationToken
            ) =>
            {
                var payment = Guard.Found(await database.Payments.AsNoTracking().SingleOrDefaultAsync(payment => payment.Id == id && payment.IsSimulation, cancellationToken));
                Guard.Found(await database.Orders.AsNoTracking().SingleOrDefaultAsync(order => order.Id == payment.OrderId && order.UserId == actor.UserId, cancellationToken));
                return await service.PaymentResultAsync(
                    new PaymentWebhook(
                        "sim-pay:" + id + ":" + request.Success,
                        id,
                        payment.ProviderReference,
                        payment.Amount,
                        payment.Currency,
                        request.Success ? "Paid" : "Failed"
                    ),
                    cancellationToken
                );
            }
        );

        sim.MapPost(
            "/refunds/{id:guid}/settle",
            async (
                Guid id,
                SimulatePaymentRequest request,
                IBboneDb database,
                IActor actor,
                CommerceService service,
                CancellationToken cancellationToken
            ) =>
            {
                var refund = Guard.Found(await database.Refunds.AsNoTracking().SingleOrDefaultAsync(refund => refund.Id == id, cancellationToken));
                var payment = Guard.Found(await database.Payments.AsNoTracking().SingleOrDefaultAsync(payment => payment.Id == refund.PaymentId && payment.IsSimulation, cancellationToken));
                Guard.Found(await database.Orders.AsNoTracking().SingleOrDefaultAsync(order => order.Id == payment.OrderId && order.UserId == actor.UserId, cancellationToken));
                return await service.RefundResultAsync(
                    new RefundWebhook("sim-ref:" + id + ":" + request.Success, id, refund.ProviderReference, refund.Amount, request.Success ? "Succeeded" : "Failed"),
                    cancellationToken
                );
            }
        );
    }
}
