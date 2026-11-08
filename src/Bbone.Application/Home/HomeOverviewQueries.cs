using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record ArticlePreview(Guid Id, string Title, string Slug, string Category, string CoverImageUrl = "");
public sealed record HomeOverview(IReadOnlyList<Clinic> Clinics, IReadOnlyList<Product> Products,
    IReadOnlyList<ArticlePreview> Articles, Appointment? NextAppointment, IReadOnlyList<HomeSection> Content);

/// <summary>Composition only: catalogue/publication rules are reused from their owning modules.</summary>
public sealed class HomeOverviewQueries(IBboneDb database, IActor actor, TimeProvider clock,
    CatalogService catalog, CareService care, DiscoveryService discovery)
{
    public async Task<HomeOverview> GetAsync(CancellationToken cancellationToken)
    {
        var clinics = await catalog.ClinicsAsync(null, new PageRequest(1, 6), cancellationToken);
        var products = await catalog.ProductsAsync(null, null, null, null, null, null, new PageRequest(1, 6), cancellationToken);
        var articles = await care.ArticlesAsync(null, null, new PageRequest(1, 6), cancellationToken);
        Appointment? next = null;
        if (actor.UserId != Guid.Empty)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            next = await database.Appointments.AsNoTracking().Where(x => x.UserId == actor.UserId &&
                x.Status == AppointmentStatus.Confirmed && x.StartsAt > now).OrderBy(x => x.StartsAt).FirstOrDefaultAsync(cancellationToken);
        }
        return new(clinics.Items, products.Items,
            articles.Items.Select(x => new ArticlePreview(x.Id, x.Title, x.Slug, x.Category, x.CoverImageUrl)).ToArray(), next,
            await discovery.HomeContentAsync(false, cancellationToken));
    }
}

