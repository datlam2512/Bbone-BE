using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class DirectoryService(IBboneDb database)
{
    private IQueryable<DirectoryProduct> Products => database.DirectoryProducts.AsNoTracking();

    public async Task<object> ProductsAsync(string? search, string? bodyArea, CancellationToken cancellationToken)
    {
        var query = Products.Where(product => product.Sizes.Count(size => size.ManagedProductId != null) > 1 &&
            product.Sizes.Any(size => database.Products.Any(item => item.Id == size.ManagedProductId && item.Active && item.Published)));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(product => product.Name.ToLower().Contains(term) ||
                product.Brand.ToLower().Contains(term) ||
                product.Sizes.Any(size => size.Sku.ToLower().Contains(term)));
        }
        if (!string.IsNullOrWhiteSpace(bodyArea))
            query = query.Where(product => product.BodyArea == bodyArea);

        var products = await query.OrderBy(product => product.DisplayOrder).ThenBy(product => product.Slug)
            .Include(product => product.Sizes).ToListAsync(cancellationToken);
        return products.Select(ProductView);
    }

    public async Task<object> ProductAsync(string slug, CancellationToken cancellationToken)
    {
        var product = Guard.Found(await Products.Include(item => item.Sizes)
            .SingleOrDefaultAsync(item => item.Slug == slug, cancellationToken));
        return ProductView(product);
    }

    public async Task<object> ClinicsAsync(string? search, string? area, CancellationToken cancellationToken)
    {
        var query = database.DirectoryClinics.AsNoTracking().Where(clinic => clinic.ManagedClinicId == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(clinic => clinic.Name.ToLower().Contains(term) || clinic.Address.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(area))
            query = query.Where(clinic => clinic.Area == area);

        return await query.OrderBy(clinic => clinic.DisplayOrder).ThenBy(clinic => clinic.Slug)
            .Select(item => new
            {
                clinic = new { id = item.Slug, item.Name, item.Address, item.Phone },
                item.SourceUrl
            }).ToListAsync(cancellationToken);
    }

    private static object ProductView(DirectoryProduct product) => new
    {
        id = product.Slug, product.Name, product.Brand, isGrouped = true,
        sizes = product.Sizes.OrderBy(size => size.DisplayOrder)
            .Select(size => new { size.Size, size.Sku, productId = size.ManagedProductId }).ToArray()
    };
}
