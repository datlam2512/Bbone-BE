using System.Security.Cryptography;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class PrivateAttachmentService(IBboneDb database, IActor actor, IFileScanner scanner,
    IPrivateFileStore files, ApplicationOperations operations, TimeProvider clock)
{
    private async Task AuthorizeAsync(string kind, Guid targetId, bool upload, CancellationToken cancellationToken)
    {
        if (kind == "Return")
        {
            var returned = Guard.Found(await database.ReturnRequests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == targetId, cancellationToken));
            Guard.Against(returned.UserId != actor.UserId && !actor.Is(Roles.Admin, Roles.Commerce), "NOT_FOUND", "Không tìm thấy dữ liệu.", 404);
            return;
        }
        Guard.Against(kind != "Clinical", "INVALID_FILE_TARGET", "Loại hồ sơ không hợp lệ.");
        var record = Guard.Found(await database.ClinicalRecords.AsNoTracking().SingleOrDefaultAsync(x => x.Id == targetId, cancellationToken));
        var encounter = Guard.Found(await database.Encounters.AsNoTracking().SingleOrDefaultAsync(x => x.Id == record.EncounterId, cancellationToken));
        if (!upload && encounter.PatientId == actor.UserId && record.SignedAt != null && record.PublishedToPatient) return;
        Guard.Against(!actor.Is(Roles.Doctor) || encounter.DoctorId != actor.UserId || (upload && record.SignedAt != null),
            "NOT_FOUND", "Không tìm thấy dữ liệu hoặc hồ sơ đã chốt.", 404);
        await actor.RequireClinicAsync(encounter.ClinicId, cancellationToken);
    }

    public async Task<PrivateAttachment> UploadAsync(string kind, Guid targetId, string fileName, string contentType, byte[] bytes, CancellationToken cancellationToken)
    {
        await AuthorizeAsync(kind, targetId, true, cancellationToken);
        Guard.Against(bytes.Length is < 1 or > 5_242_880, "INVALID_FILE_SIZE", "Tệp tối đa 5 MB.");
        var valid = contentType switch
        {
            "application/pdf" => bytes.AsSpan().StartsWith("%PDF-"u8),
            "image/png" => bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            "image/jpeg" => bytes.Length > 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255,
            _ => false
        };
        Guard.Against(!valid, "INVALID_FILE_TYPE", "Chỉ nhận PDF, PNG hoặc JPEG đúng định dạng.");
        await scanner.ScanAsync(bytes, cancellationToken); // No public or private file is accepted before a clean verdict.
        var attachment = new PrivateAttachment { OwnerId = actor.UserId, TargetKind = kind, TargetId = targetId,
            FileName = Guard.Text(Path.GetFileName(fileName.Replace('\\', '/')), "Tên file", 200),
            ContentType = contentType, StorageKey = Guid.NewGuid().ToString("N"), Length = bytes.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(bytes)), ScannedAt = clock.GetUtcNow().UtcDateTime };
        await files.WriteAsync(attachment.StorageKey, bytes, cancellationToken);
        database.PrivateAttachments.Add(attachment);
        operations.RecordAudit("PrivateAttachmentUploaded", attachment);
        await database.SaveChangesAsync(cancellationToken);
        return attachment;
    }

    public async Task<(PrivateAttachment Metadata, byte[] Bytes)> DownloadAsync(Guid id, CancellationToken cancellationToken)
    {
        var attachment = Guard.Found(await database.PrivateAttachments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken));
        await AuthorizeAsync(attachment.TargetKind, attachment.TargetId, false, cancellationToken);
        var bytes = await files.ReadAsync(attachment.StorageKey, cancellationToken);
        Guard.Against(Convert.ToHexString(SHA256.HashData(bytes)) != attachment.Sha256, "FILE_INTEGRITY_FAILED", "Tệp không khớp mã kiểm tra.", 409);
        operations.RecordAudit("PrivateAttachmentDownloaded", attachment);
        await database.SaveChangesAsync(cancellationToken);
        return (attachment, bytes);
    }
}
