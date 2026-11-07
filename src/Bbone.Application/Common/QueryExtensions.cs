using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public static class QueryExtensions
{
    /// <summary>The caller supplies a stable OrderBy. EF contexts must not run these queries in parallel.</summary>

    public static async Task<Paged<T>> PageAsync<T>(this IQueryable<T> query, PageRequest pagination, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        if (total == 0)
        {
            return new Paged<T>([], 0, pagination.Number, pagination.Limit);
        }

        var items = await query.Skip(pagination.Offset).Take(pagination.Limit).ToListAsync(cancellationToken);
        return new Paged<T>(items, total, pagination.Number, pagination.Limit);
    }
}
