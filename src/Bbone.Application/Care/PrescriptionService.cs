using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bbone.Application;

public sealed record MedicationInput(string Code, string Name, string Strength, string Unit, bool Active, Guid? Version);
public sealed record PrescribedItem(Guid MedicationId, string Dose, string Route, string Frequency, int Days, int Quantity, string Instructions);
public sealed record PrescriptionInput(Guid ClinicalRecordId, PrescribedItem[] Items, string Note);
public sealed record PrescriptionSignInput(Guid Version, bool PublishToPatient);
public sealed record PrescriptionRevocationInput(string Reason);

public sealed class PrescriptionService(IBboneDb database, IActor actor, ApplicationOperations operations,
    IOptions<BusinessOptions> options, IPrescriptionSigner signer, TimeProvider clock)
{
    public Task<Paged<Medication>> MedicationsAsync(string? search, PageRequest page, CancellationToken cancellationToken)
    {
        var query = database.Medications.AsNoTracking().Where(x => x.Active);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search) || x.Code.Contains(search));
        return query.OrderBy(x => x.Name).ThenBy(x => x.Id).PageAsync(page, cancellationToken);
    }

    public async Task<Medication> SaveMedicationAsync(Guid? id, MedicationInput request, CancellationToken cancellationToken)
    {
        var drug = id.HasValue ? Guard.Found(await database.Medications.FindAsync([id.Value], cancellationToken)) : new Medication();
        if (id.HasValue) Guard.Version(drug, request.Version ?? Guid.Empty);
        drug.Code = Guard.Text(request.Code, "Mã thuốc", 100);
        drug.Name = Guard.Text(request.Name, "Tên thuốc", 300);
        drug.Strength = Guard.Text(request.Strength, "Hàm lượng", 200);
        drug.Unit = Guard.Text(request.Unit, "Đơn vị", 80);
        drug.Active = request.Active;
        if (!id.HasValue) database.Medications.Add(drug);
        operations.RecordAudit("MedicationSaved", drug);
        await database.SaveChangesAsync(cancellationToken);
        return drug;
    }

    private async Task<ClinicalRecord> RequireDoctorAsync(Guid recordId, CancellationToken cancellationToken)
    {
        Guard.Against(!options.Value.PrescriptionsEnabled, "PRESCRIPTIONS_DISABLED", "Kê đơn chưa được phê duyệt bật.", 503);
        var record = Guard.Found(await database.ClinicalRecords.FindAsync([recordId], cancellationToken));
        var encounter = Guard.Found(await database.Encounters.FindAsync([record.EncounterId], cancellationToken));
        await actor.RequireClinicAsync(encounter.ClinicId, cancellationToken);
        Guard.Against(!actor.Is(Roles.Doctor) || encounter.DoctorId != actor.UserId || record.AuthorId != actor.UserId,
            "FORBIDDEN", "Chỉ bác sĩ phụ trách hồ sơ kê đơn.", 403);
        Guard.Against(record.SignedAt == null, "UNSIGNED_CLINICAL_RECORD", "Cần chốt hồ sơ trước khi ký đơn.", 409);
        return record;
    }

    public async Task<Prescription> CreateAsync(PrescriptionInput request, CancellationToken cancellationToken)
    {
        var record = await RequireDoctorAsync(request.ClinicalRecordId, cancellationToken);
        var encounter = Guard.Found(await database.Encounters.FindAsync([record.EncounterId], cancellationToken));
        Guard.Against(request.Items.Length is < 1 or > 30 || request.Items.Select(x => x.MedicationId).Distinct().Count() != request.Items.Length,
            "INVALID_PRESCRIPTION", "Cần 1–30 thuốc, không trùng.");
        var snapshots = new List<object>();
        foreach (var item in request.Items)
        {
            var drug = Guard.Found(await database.Medications.AsNoTracking().SingleOrDefaultAsync(x => x.Id == item.MedicationId && x.Active, cancellationToken));
            Guard.Against(item.Days is < 1 or > 365 || item.Quantity is < 1 or > 10000, "INVALID_PRESCRIPTION", "Số ngày/số lượng không hợp lệ.");
            snapshots.Add(new { drug.Id, drug.Code, drug.Name, drug.Strength, drug.Unit,
                dose = Guard.Text(item.Dose, "Liều", 200), route = Guard.Text(item.Route, "Đường dùng", 100),
                frequency = Guard.Text(item.Frequency, "Tần suất", 200), item.Days, item.Quantity,
                instructions = Guard.Text(item.Instructions, "Dặn dò", 1000, false) });
        }
        var prescription = new Prescription { ClinicalRecordId = record.Id, DoctorId = actor.UserId, PatientId = encounter.PatientId,
            ItemsJson = JsonSerializer.Serialize(snapshots), Note = Guard.Text(request.Note, "Lưu ý", 2000, false) };
        database.Prescriptions.Add(prescription);
        operations.RecordAudit("PrescriptionDrafted", prescription);
        await database.SaveChangesAsync(cancellationToken);
        return prescription;
    }

    public Task<Prescription> SignAsync(Guid id, PrescriptionSignInput request, string key, CancellationToken cancellationToken) =>
        operations.ExecuteOnceAsync("prescription-sign", key, new { id, request }, async () =>
        {
            var prescription = Guard.Found(await database.Prescriptions.FindAsync([id], cancellationToken));
            await RequireDoctorAsync(prescription.ClinicalRecordId, cancellationToken);
            Guard.Version(prescription, request.Version);
            Guard.Against(prescription.SignedAt != null, "SIGNED_IMMUTABLE", "Đơn đã ký không được ghi đè.", 409);
            var signedAt = clock.GetUtcNow().UtcDateTime;
            var payload = JsonSerializer.Serialize(new { prescription.Id, prescription.ClinicalRecordId, prescription.PatientId,
                prescription.DoctorId, prescription.ItemsJson, prescription.Note, signedAt });
            var bytes = Encoding.UTF8.GetBytes(payload);
            var signature = await signer.SignAsync(actor.UserId, bytes, cancellationToken);
            prescription.CanonicalPayload = payload;
            prescription.ContentHash = Convert.ToHexString(SHA256.HashData(bytes));
            prescription.Signature = signature.Signature;
            prescription.Certificate = signature.Certificate;
            prescription.SignedAt = signedAt;
            prescription.PublishedToPatient = request.PublishToPatient;
            operations.RecordAudit("PrescriptionSigned", prescription);
            return prescription;
        }, cancellationToken);

    public async Task<object> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var prescription = Guard.Found(await database.Prescriptions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken));
        if (actor.UserId == prescription.PatientId)
            Guard.Against(prescription.SignedAt == null || !prescription.PublishedToPatient, "NOT_FOUND", "Không tìm thấy đơn thuốc.", 404);
        else
        {
            Guard.Against(!actor.Is(Roles.Doctor) || prescription.DoctorId != actor.UserId, "NOT_FOUND", "Không tìm thấy đơn thuốc.", 404);
            var record = Guard.Found(await database.ClinicalRecords.FindAsync([prescription.ClinicalRecordId], cancellationToken));
            var encounter = Guard.Found(await database.Encounters.FindAsync([record.EncounterId], cancellationToken));
            await actor.RequireClinicAsync(encounter.ClinicId, cancellationToken);
        }
        return new { prescription, revocation = await database.PrescriptionRevocations.AsNoTracking().SingleOrDefaultAsync(x => x.PrescriptionId == id, cancellationToken) };
    }

    public async Task<PrescriptionRevocation> RevokeAsync(Guid id, PrescriptionRevocationInput request, CancellationToken cancellationToken)
    {
        var prescription = Guard.Found(await database.Prescriptions.FindAsync([id], cancellationToken));
        await RequireDoctorAsync(prescription.ClinicalRecordId, cancellationToken);
        Guard.Against(prescription.SignedAt == null, "UNSIGNED_PRESCRIPTION", "Đơn chưa được ký.", 409);
        var revocation = new PrescriptionRevocation { PrescriptionId = id, DoctorId = actor.UserId, Reason = Guard.Text(request.Reason, "Lý do thu hồi", 1000) };
        database.PrescriptionRevocations.Add(revocation);
        operations.RecordAudit("PrescriptionRevoked", prescription, revocation.Reason);
        await database.SaveChangesAsync(cancellationToken);
        return revocation;
    }
}
