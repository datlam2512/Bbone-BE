using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Bbone.Infrastructure.Background;

public sealed class MaintenanceWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<MaintenanceWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError("Maintenance failed {ErrorType}", ex.GetType().Name);
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBboneDb>();
        var now = clock.GetUtcNow().UtcDateTime;
        await using (var tx = await db.BeginTransactionAsync(cancellationToken))
        {
            foreach (var h in await db.BookingHolds.Where(x => !x.Released && !x.Converted && x.ExpiresAt <= now).OrderBy(x => x.SlotId).Take(100).ToListAsync(cancellationToken))
            {
                var slot = Guard.Found(await db.Slots.FindAsync([h.SlotId], cancellationToken));
                slot.Reserved--;
                h.Released = true;
            }

            foreach (var o in await db.Orders.Where(x => x.Status == OrderStatus.PendingPayment && x.ExpiresAt <= now).OrderBy(x => x.ExpiresAt).ThenBy(x => x.Id).Take(100).ToListAsync(cancellationToken))
            {
                await CommerceService.ReleaseInventoryAsync(db, o, cancellationToken);
                o.Status = OrderStatus.Cancelled;
                if (o.PaymentStatus != PaymentStatus.Paid)
                {
                    o.PaymentStatus = PaymentStatus.Expired;
                }
            }

            var upcoming = await db.Appointments.Where(x => x.Status == AppointmentStatus.Confirmed && x.StartsAt > now && x.StartsAt <= now.AddHours(24) && x.LastReminderStartsAt != x.StartsAt).OrderBy(x => x.StartsAt).ThenBy(x => x.Id).Take(100)
                .ToListAsync(cancellationToken);
            foreach (var appointment in upcoming)
            {
                var eventKey = "reminder:" + appointment.Id + ":" + appointment.StartsAt.Ticks;
                if (!await db.Notifications.AnyAsync(x => x.EventKey == eventKey, cancellationToken))
                {
                    appointment.LastReminderStartsAt = appointment.StartsAt;
                    appointment.UpdatedAt = now;
                    var reminderId = Guid.NewGuid();
                    db.OutboxMessages.Add(new OutboxMessage { Kind = "Notification", Payload = System.Text.Json.JsonSerializer.Serialize(new { notificationId = reminderId, userId = appointment.UserId, appointmentId = appointment.Id, appointmentStartsAt = appointment.StartsAt }) });
                    db.Notifications.Add(new Notification
                        {
                            Id = reminderId,
                            UserId = appointment.UserId,
                            EventKey = eventKey,
                            Title = "Bạn có lịch khám trong 24 giờ tới",
                            Link = "/appointments/" + appointment.Id
                        });
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }

        foreach (var revision in await db.ArticleRevisions.Where(x => x.Status == "Approved" && x.PublishAt <= now)
            .OrderBy(x => x.PublishAt).Take(50).ToListAsync(cancellationToken))
        {
            await PublishingService.ApplyAsync(db, revision, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);

        await ScheduledPriceService.ApplyDueAsync(db, now, cancellationToken);
        var jobs = await db.OutboxMessages.Where(x => (x.Status == "Pending" && (x.NextAttemptAt == null || x.NextAttemptAt <= now))
            || (x.Status == "Processing" && x.UpdatedAt < now.AddMinutes(-5)))
            .OrderBy(x => x.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);
        foreach (var job in jobs)
        {
            job.Status = "Processing";
            job.Attempts++;
            await db.SaveChangesAsync(cancellationToken);
            try
            {
                switch (job.Kind)
                {
                    case "PaymentCreate":
                    {
                        var p = Guard.Found(await db.Payments.FindAsync([Guid.Parse(job.Payload)], cancellationToken));
                        var result = await scope.ServiceProvider.GetRequiredService<IExternalPayments>().CreateAsync(p.Id, p.Amount, cancellationToken);
                        p.ProviderReference = result.Reference;
                        p.CheckoutUrl = result.Url;
                        break;
                    }

                    case "RefundCreate":
                    {
                        var r = Guard.Found(await db.Refunds.FindAsync([Guid.Parse(job.Payload)], cancellationToken));
                        var p = Guard.Found(await db.Payments.FindAsync([r.PaymentId], cancellationToken));
                        r.ProviderReference = await scope.ServiceProvider.GetRequiredService<IExternalPayments>().RefundAsync(r.Id, p.ProviderReference, r.Amount, cancellationToken);
                        r.Status = RefundStatus.Processing;
                        break;
                    }

                    case "Notification":
                    job.Status = "InboxOnly";
                    break;
                    default:
                    await scope.ServiceProvider.GetRequiredService<IMessageTransport>().SendAsync(job, cancellationToken);
                    break;
                }

                if (job.Status == "Processing")
                {
                    job.Status = "Completed";
                }

                job.ProcessedAt = now;
                job.Payload = job.Kind == "Identity" ? "{}" : job.Payload;
                job.LastError = "";
            }
            catch (BusinessException ex)
            {
                job.LastError = ex.Code;
                job.Status = job.Attempts >= 5 ? "NeedsReview" : "Pending";
                job.NextAttemptAt = now.AddSeconds(Math.Min(3600, Math.Pow(2, job.Attempts) * 15));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                job.LastError = ex.GetType().Name;
                job.Status = job.Attempts >= 5 ? "NeedsReview" : "Pending";
                job.NextAttemptAt = now.AddMinutes(5);
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}



