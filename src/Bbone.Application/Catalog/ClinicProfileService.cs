using System.Text.Json;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record ClinicProfileInput(string Introduction, string[] Images, string[] Amenities, string WorkingHours, string BookingPolicy, Guid? Version);
public sealed class ClinicProfileService(IBboneDb database, IActor actor, ApplicationOperations operations)
{
    public async Task<ClinicProfile?> GetAsync(Guid clinicId, CancellationToken cancellationToken)
    {
        Guard.Found(await database.Clinics.AsNoTracking().SingleOrDefaultAsync(x => x.Id == clinicId && x.Active, cancellationToken));
        return await database.ClinicProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.ClinicId == clinicId, cancellationToken);
    }
    public async Task<ClinicProfile> SaveAsync(Guid clinicId, ClinicProfileInput request, CancellationToken cancellationToken)
    {
        await actor.RequireClinicAsync(clinicId, cancellationToken);
        Guard.Found(await database.Clinics.FindAsync([clinicId], cancellationToken));
        Guard.Against(request.Images.Length > 20 || request.Amenities.Length > 30, "INVALID_PROFILE", "Quá nhiều ảnh hoặc tiện ích.");
        foreach (var image in request.Images)
            Guard.Against(!Uri.TryCreate(image, UriKind.Absolute, out var uri) || uri.Scheme != "https" || image.Length > 500,
                "INVALID_IMAGE_URL", "Ảnh cần URL HTTPS.");
        foreach (var amenity in request.Amenities) Guard.Text(amenity, "Tiện ích", 100);
        var profile = await database.ClinicProfiles.SingleOrDefaultAsync(x => x.ClinicId == clinicId, cancellationToken);
        if (profile == null) { profile = new ClinicProfile { ClinicId = clinicId }; database.ClinicProfiles.Add(profile); }
        else Guard.Version(profile, request.Version ?? Guid.Empty);
        profile.Introduction = Guard.Text(request.Introduction, "Giới thiệu", 10000, false);
        profile.ImagesJson = JsonSerializer.Serialize(request.Images);
        profile.AmenitiesJson = JsonSerializer.Serialize(request.Amenities);
        profile.WorkingHours = Guard.Text(request.WorkingHours, "Giờ làm việc", 1000);
        profile.BookingPolicy = Guard.Text(request.BookingPolicy, "Chính sách", 2000);
        operations.RecordAudit("ClinicProfileSaved", profile);
        await database.SaveChangesAsync(cancellationToken);
        return profile;
    }
}
