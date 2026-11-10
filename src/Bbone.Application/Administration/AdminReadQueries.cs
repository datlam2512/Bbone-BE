using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;
/// <summary>Read-only administration queries. Route policies still control access to each operation.</summary>
public sealed class AdminReadQueries(IBboneDb database, IActor actor)
{
    public Task<Paged<Coupon>> CouponsAsync(PageRequest page, CancellationToken cancellationToken) => database.Coupons.AsNoTracking().OrderByDescending(coupon => coupon.CreatedAt).ThenBy(coupon => coupon.Id).PageAsync(page, cancellationToken);

    public Task<Paged<Product>> ProductsAsync(PageRequest page, CancellationToken cancellationToken) => database.Products.AsNoTracking().OrderBy(product => product.Name).ThenBy(product => product.Id).PageAsync(page, cancellationToken);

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
