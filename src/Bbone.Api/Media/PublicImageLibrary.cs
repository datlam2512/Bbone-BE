using System.Text.Json;
using Bbone.Application;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api.Media;
public sealed record ImageArchiveInput(bool Archived);
public sealed class PublicImageLibrary(PublicImageStore files, IBboneDb database, IActor actor)
{
    private static Guid Id(FileInfo file) => Guid.ParseExact(Path.GetFileNameWithoutExtension(file.Name),"N");
    public async Task<object> ListAsync(bool archived, PageRequest page, CancellationToken cancellationToken) {
        var all = files.Files(archived).Where(file=>Guid.TryParseExact(Path.GetFileNameWithoutExtension(file.Name),"N",out _))
            .OrderByDescending(file=>file.CreationTimeUtc).ThenBy(file=>file.Name).ToArray();
        var selected = all.Skip(page.Offset).Take(page.Limit).ToArray();
        var urls = selected.Select(file=>$"/media/uploads/{Id(file):N}.webp").ToArray();
        var uses = await UsesAsync(urls,cancellationToken);
        return new {items=selected.Select(file=>new {id=Id(file),url=$"/media/uploads/{Id(file):N}.webp",size=file.Length,createdAt=file.CreationTimeUtc,archived,
            usageKinds=uses[$"/media/uploads/{Id(file):N}.webp"].ToArray()}),total=all.Length,page=page.Number,size=page.Limit};
    }
    private async Task<Dictionary<string,HashSet<string>>> UsesAsync(string[] urls,CancellationToken cancellationToken) {
        var result=urls.ToDictionary(url=>url,_=>new HashSet<string>());
        if(urls.Length==0)return result;
        foreach(var url in await database.Products.AsNoTracking().Where(x=>urls.Contains(x.ImageUrl)).Select(x=>x.ImageUrl).ToListAsync(cancellationToken))result[url].Add("Sản phẩm");
        foreach(var url in await database.Articles.AsNoTracking().Where(x=>urls.Contains(x.CoverImageUrl)).Select(x=>x.CoverImageUrl).ToListAsync(cancellationToken))result[url].Add("Bài viết");
        foreach(var url in await database.ArticleRevisions.AsNoTracking().Where(x=>urls.Contains(x.CoverImageUrl)).Select(x=>x.CoverImageUrl).ToListAsync(cancellationToken))result[url].Add("Bản sửa bài viết");
        foreach(var json in await database.ClinicProfiles.AsNoTracking().Where(x=>x.ImagesJson.Contains("/media/uploads/")).Select(x=>x.ImagesJson).ToListAsync(cancellationToken))
            foreach(var url in JsonSerializer.Deserialize<string[]>(json) ?? [])if(result.TryGetValue(url,out var kinds))kinds.Add("Cơ sở");
        return result;
    }
    public async Task SetArchivedAsync(Guid id,bool archived,CancellationToken cancellationToken) {
        Guard.Against(!actor.Is(Roles.Admin),"FORBIDDEN","Chỉ quản trị được lưu trữ hoặc khôi phục ảnh.",403);
        if(archived) {
            var url=$"/media/uploads/{id:N}.webp";
            var uses=await UsesAsync([url],cancellationToken);
            Guard.Against(uses[url].Count>0,"IMAGE_IN_USE","Ảnh đang được sử dụng, không thể lưu trữ.",409);
        }
        files.SetArchived(id,archived);
    }
}
