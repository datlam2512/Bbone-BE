using Bbone.Application;
using Bbone.Domain;
using Microsoft.AspNetCore.Http.Features;

namespace Bbone.Api.Routing;

public sealed record AttachmentUploadForm(IFormFile File);

public static class PrivateAttachmentEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var attachments = api.MapGroup("/attachments").RequireAuthorization().WithTags("Private attachments");
        attachments.MapPost("/{kind}/{targetId:guid}", async (string kind, Guid targetId, HttpContext context,
            PrivateAttachmentService service, CancellationToken cancellationToken) =>
        {
            var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (limit is { IsReadOnly: false }) limit.MaxRequestBodySize = 6_291_456;
            Guard.Against(!context.Request.HasFormContentType, "MULTIPART_REQUIRED", "Gửi multipart/form-data với trường file.");
            var form = await context.Request.ReadFormAsync(cancellationToken);
            var file = Guard.Found(form.Files.GetFile("file"));
            Guard.Against(file.Length is < 1 or > 5_242_880 || form.Files.Count != 1, "INVALID_FILE_SIZE", "Một tệp, tối đa 5 MB.");
            await using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, cancellationToken);
            var saved = await service.UploadAsync(kind, targetId, file.FileName, file.ContentType, buffer.ToArray(), cancellationToken);
            return Results.Ok(new { saved.Id, saved.FileName, saved.ContentType, saved.Length, saved.Sha256, saved.ScannedAt });
        }).Accepts<AttachmentUploadForm>("multipart/form-data").WithSummary("Tải bằng chứng riêng tư, multipart/form-data trường file; cần ClamAV hoạt động");
        attachments.MapGet("/{id:guid}", async (Guid id, PrivateAttachmentService service, CancellationToken cancellationToken) =>
        {
            var file = await service.DownloadAsync(id, cancellationToken);
            return Results.File(file.Bytes, file.Metadata.ContentType, file.Metadata.FileName);
        });
    }
}

