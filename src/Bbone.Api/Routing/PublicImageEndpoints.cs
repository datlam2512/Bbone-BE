using Bbone.Application;
using Bbone.Domain;
using Bbone.Api.Media;
using Microsoft.AspNetCore.Http.Features;

namespace Bbone.Api.Routing;
public static class PublicImageEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/admin/media", (bool? archived,int? page,int? size,PublicImageLibrary library,CancellationToken cancellationToken) =>
            library.ListAsync(archived ?? false,new PageRequest(page ?? 1,size ?? 20),cancellationToken))
            .RequireAuthorization(policy=>policy.RequireRole(Roles.Admin,Roles.Commerce,Roles.Editor,Roles.Doctor)).WithTags("Admin / Public images");
        api.MapPost("/admin/media/{id:guid}/archive", async (Guid id,ImageArchiveInput request,PublicImageLibrary library,CancellationToken cancellationToken) => {
            await library.SetArchivedAsync(id,request.Archived,cancellationToken);return Results.NoContent();
        }).RequireAuthorization(ApiPolicies.Admin).WithTags("Admin / Public images");
        api.MapPost("/admin/media/{kind}", async (string kind, HttpContext context, IActor actor, PublicImageStore store, CancellationToken cancellationToken) =>
        {
            var permitted = kind switch {
                "products" => actor.Is(Roles.Admin, Roles.Commerce),
                "clinics" => actor.Is(Roles.Admin),
                "articles" => actor.Is(Roles.Admin, Roles.Editor, Roles.Doctor),
                _ => false
            };
            Guard.Against(!permitted, "FORBIDDEN", "Bạn không có quyền tải ảnh cho danh mục này.", 403);
            var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (limit is { IsReadOnly: false }) limit.MaxRequestBodySize = PublicImageStore.MaximumBytes + 65536;
            Guard.Against(!context.Request.HasFormContentType, "MULTIPART_REQUIRED", "Gửi multipart/form-data với trường file.");
            var form = await context.Request.ReadFormAsync(cancellationToken);
            Guard.Against(form.Files.Count != 1 || form.Files.GetFile("file") == null, "IMAGE_REQUIRED", "Chọn một ảnh để tải lên.");
            return Results.Ok(await store.SaveAsync(form.Files.GetFile("file")!, kind, cancellationToken));
        }).RequireAuthorization().Accepts<AttachmentUploadForm>("multipart/form-data").WithTags("Admin / Public images");
    }

    public static void MapFiles(WebApplication app)
    {
        app.MapGet("/media/uploads/{id:guid}.webp", (Guid id, HttpContext context, PublicImageStore store) => {
            var path = store.FilePath(id);
            if (!File.Exists(path)) return Results.NotFound();
            context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
            return Results.File(path, "image/webp");
        }).AllowAnonymous().ExcludeFromDescription();
    }
}
