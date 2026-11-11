using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;
/// <summary>Read-only administration queries. Route policies still control access to each operation.</summary>
public sealed class AdminReadQueries(IBboneDb database, IActor actor)
{
    public Task<Paged<Coupon>> CouponsAsync(PageRequest page, CancellationToken cancellationToken) => database.Coupons.AsNoTracking().OrderByDescending(coupon => coupon.CreatedAt).ThenBy(coupon => coupon.Id).PageAsync(page, cancellationToken);

    public Task<Paged<Product>> ProductsAsync(PageRequest page, CancellationToken cancellationToken) => database.Products.AsNoTracking().OrderBy(product => product.Name).ThenBy(product => product.Id).PageAsync(page, cancellationToken);

    public async Task<Paged<object>> ProductDirectoryPageAsync(PageRequest page, CancellationToken cancellationToken)
    {
        var store = await ProductsAsync(page, cancellationToken);
        var directory = database.DirectoryProducts.AsNoTracking()
            .Where(product => !product.Sizes.Any(size => size.ManagedProductId != null));
        var total = await directory.CountAsync(cancellationToken);
        var references = await directory.OrderBy(item => item.DisplayOrder).ThenBy(item => item.Slug)
            .Skip(Math.Max(0, page.Offset - store.Total)).Take(page.Limit - store.Items.Count)
            .Select(item => new { id = item.Slug, item.Name, item.SourceUrl, category = item.BodyArea })
            .ToListAsync(cancellationToken);
        return new(store.Items.Cast<object>().Concat(references).ToArray(), store.Total + total, page.Number, page.Limit);
    }

    public async Task<Paged<Clinic>> ClinicsAsync(PageRequest page, CancellationToken cancellationToken)
    {
        var result = await database.Clinics.AsNoTracking().OrderBy(clinic => clinic.Name).ThenBy(clinic => clinic.Id).PageAsync(page, cancellationToken);
        var ids = result.Items.Select(clinic => clinic.Id).ToArray();
        var profiles = await database.ClinicProfiles.AsNoTracking().Where(profile => ids.Contains(profile.ClinicId)).ToListAsync(cancellationToken);
        foreach (var clinic in result.Items)
        {
            var profile = profiles.SingleOrDefault(item => item.ClinicId == clinic.Id);
            clinic.ProfileVersion = profile?.Version;
            clinic.ImageUrl = profile == null ? "" : System.Text.Json.JsonSerializer.Deserialize<string[]>(profile.ImagesJson)?.FirstOrDefault() ?? "";
        }
        return result;
    }

    public async Task<Paged<object>> ClinicDirectoryPageAsync(PageRequest page, CancellationToken cancellationToken)
    {
        var managed = await ClinicsAsync(page, cancellationToken);
        var directory = database.DirectoryClinics.AsNoTracking().Where(clinic => clinic.ManagedClinicId == null);
        var total = await directory.CountAsync(cancellationToken);
        var references = await directory.OrderBy(item => item.DisplayOrder).ThenBy(item => item.Slug)
            .Skip(Math.Max(0, page.Offset - managed.Total)).Take(page.Limit - managed.Items.Count)
            .Select(item => new { id = item.Slug, item.Name, item.SourceUrl, item.Address })
            .ToListAsync(cancellationToken);
        return new(managed.Items.Cast<object>().Concat(references).ToArray(), managed.Total + total, page.Number, page.Limit);
    }

    public async Task<Paged<ClinicService>> ServicesAsync(Guid clinicId, PageRequest page, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(clinicId, cancellationToken);
        return await database.ClinicServices.AsNoTracking().Where(service => service.ClinicId == clinicId).OrderBy(service => service.Name).ThenBy(service => service.Id)
            .PageAsync(page, cancellationToken);
    }

    public Task<Paged<Article>> ArticlesAsync(PageRequest page, CancellationToken cancellationToken) => database.Articles.AsNoTracking().Where(article => article.AuthorId == actor.UserId || actor.Role == Roles.Admin || actor.Role == Roles.Doctor
        || actor.Role == Roles.Reviewer)
        .OrderByDescending(article => article.CreatedAt)
        .ThenBy(article => article.Id)
        .PageAsync(page, cancellationToken);

    public Task<Paged<ScreeningDefinition>> ScreeningDefinitionsAsync(PageRequest page, CancellationToken cancellationToken) => database.ScreeningDefinitions.AsNoTracking().OrderByDescending(definition => definition.CreatedAt).ThenBy(definition => definition.Id)
        .PageAsync(page, cancellationToken);

    public Task<Paged<Refund>> RefundsAsync(PageRequest page, CancellationToken cancellationToken) => database.Refunds.AsNoTracking().OrderByDescending(refund => refund.CreatedAt).ThenBy(refund => refund.Id).PageAsync(page, cancellationToken);

    public Task<Paged<Review>> ReviewsAsync(PageRequest page, CancellationToken cancellationToken) => database.Reviews.AsNoTracking().OrderByDescending(review => review.CreatedAt).ThenBy(review => review.Id).PageAsync(page, cancellationToken);

    public Task<Paged<DataRequest>> DataRequestsAsync(PageRequest page, CancellationToken cancellationToken) => database.DataRequests.AsNoTracking().OrderByDescending(request => request.CreatedAt).ThenBy(request => request.Id).PageAsync(page, cancellationToken);
}
