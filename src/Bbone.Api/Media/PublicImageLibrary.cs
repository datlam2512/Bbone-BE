using System.Text.Json;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api.Media;

public sealed record ImageArchiveInput(bool Archived);
public sealed record PublicImageListItem(Guid Id, string Url, long Size, DateTime CreatedAt, bool Archived, string[] UsageKinds);

public sealed class PublicImageLibrary(PublicImageStore files, IBboneDb database, IActor actor)
{
    private static Guid Id(FileInfo file) => Guid.ParseExact(Path.GetFileNameWithoutExtension(file.Name), "N");
    private static string LocalUrl(Guid id) => $"/media/uploads/{id:N}.webp";

    public async Task<object> ListAsync(bool archived, PageRequest page, CancellationToken cancellationToken)
    {
        var storedRows = await database.PublicImages.AsNoTracking().Where(image => image.Archived == archived).ToListAsync(cancellationToken);
        var stored = storedRows.Select(image => new PublicImageListItem(image.Id, image.Url, image.Size, image.CreatedAt, image.Archived, Array.Empty<string>()));
        var legacy = files.Files(archived)
            .Where(file => Guid.TryParseExact(Path.GetFileNameWithoutExtension(file.Name), "N", out _))
            .Select(file => new PublicImageListItem(Id(file), LocalUrl(Id(file)), file.Length, file.CreationTimeUtc, archived, Array.Empty<string>()));
        var all = stored.Concat(legacy).OrderByDescending(image => image.CreatedAt).ThenBy(image => image.Id).ToArray();
        var selected = all.Skip(page.Offset).Take(page.Limit).ToArray();
        var uses = await UsesAsync(selected.Select(image => image.Url).ToArray(), cancellationToken);
        var items = selected.Select(image => image with { UsageKinds = uses[image.Url].ToArray() }).ToArray();
        return new { items, total = all.Length, page = page.Number, size = page.Limit };
    }

    private async Task<Dictionary<string, HashSet<string>>> UsesAsync(string[] urls, CancellationToken cancellationToken)
    {
        var result = urls.Distinct().ToDictionary(url => url, _ => new HashSet<string>());
        if (result.Count == 0) return result;
        foreach (var url in await database.Products.AsNoTracking().Where(x => urls.Contains(x.ImageUrl)).Select(x => x.ImageUrl).ToListAsync(cancellationToken)) result[url].Add("Sản phẩm");
        foreach (var url in await database.Articles.AsNoTracking().Where(x => urls.Contains(x.CoverImageUrl)).Select(x => x.CoverImageUrl).ToListAsync(cancellationToken)) result[url].Add("Bài viết");
        foreach (var url in await database.ArticleRevisions.AsNoTracking().Where(x => urls.Contains(x.CoverImageUrl)).Select(x => x.CoverImageUrl).ToListAsync(cancellationToken)) result[url].Add("Bản sửa bài viết");
        foreach (var json in await database.ClinicProfiles.AsNoTracking().Select(x => x.ImagesJson).ToListAsync(cancellationToken))
            foreach (var url in JsonSerializer.Deserialize<string[]>(json) ?? [])
                if (result.TryGetValue(url, out var kinds)) kinds.Add("Cơ sở");
        return result;
    }

    public async Task SetArchivedAsync(Guid id, bool archived, CancellationToken cancellationToken)
    {
        Guard.Against(!actor.Is(Roles.Admin), "FORBIDDEN", "Chỉ quản trị được lưu trữ hoặc khôi phục ảnh.", 403);
        var image = await database.PublicImages.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (image != null)
        {
            if (archived)
            {
                var uses = await UsesAsync([image.Url], cancellationToken);
                Guard.Against(uses[image.Url].Count > 0, "IMAGE_IN_USE", "Ảnh đang được sử dụng, không thể lưu trữ.", 409);
            }
            image.Archived = archived;
            await database.SaveChangesAsync(cancellationToken);
            return;
        }

        if (archived)
        {
            var url = LocalUrl(id);
            var uses = await UsesAsync([url], cancellationToken);
            Guard.Against(uses[url].Count > 0, "IMAGE_IN_USE", "Ảnh đang được sử dụng, không thể lưu trữ.", 409);
        }
        files.SetArchived(id, archived);
    }
}
