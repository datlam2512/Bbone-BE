using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record ArticlePreview(Guid Id, string Title, string Slug, string Category);
public sealed record HomeOverview(
    IReadOnlyList<Clinic> Clinics,
    IReadOnlyList<Product> Products,
    IReadOnlyList<ArticlePreview> Articles,
    Appointment? NextAppointment
);
/// <summary>Public discovery content plus the current user's next appointment, if authenticated.</summary>
public sealed class HomeOverviewQueries(IBboneDb database, IActor actor, TimeProvider timeProvider)
{
    public async Task<HomeOverview> GetAsync(CancellationToken cancellationToken)
    {
        var clinics = await database.Clinics.AsNoTracking().Where(clinic => clinic.Active).OrderBy(clinic => clinic.Name).Take(6).ToListAsync(cancellationToken);
        var products = await database.Products.AsNoTracking().Where(product => product.Active && product.Published).OrderByDescending(product => product.CreatedAt)
            .Take(6)
            .ToListAsync(cancellationToken);
        var articles = await database.Articles.AsNoTracking().Where(article => article.Published).OrderByDescending(article => article.UpdatedAt).Take(6)
            .Select(article => new ArticlePreview(article.Id, article.Title, article.Slug, article.Category))
            .ToListAsync(cancellationToken);
        Appointment? nextAppointment = null;
        if (actor.UserId != Guid.Empty)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            nextAppointment = await database.Appointments.AsNoTracking().Where(appointment => appointment.UserId == actor.UserId && appointment.Status == AppointmentStatus.Confirmed
                && appointment.StartsAt > now)
                .OrderBy(appointment => appointment.StartsAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new HomeOverview(clinics, products, articles, nextAppointment);
    }
}
