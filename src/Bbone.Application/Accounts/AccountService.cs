using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class AccountService(IBboneDb database, IActor actor, ApplicationOperations operations, TimeProvider timeProvider)
{
    public Task<List<Consent>> ConsentsAsync(CancellationToken cancellationToken) => database.Consents.AsNoTracking().Where(consent => consent.UserId == actor.UserId).OrderByDescending(consent => consent.CreatedAt)
        .ToListAsync(cancellationToken);

    public async Task<Consent> ConsentAsync(string purpose, string version, bool granted, CancellationToken cancellationToken)
    {
        Guard.Against(purpose is not ("HealthScreening" or "SymptomCheck" or "Marketing" or "Push"), "INVALID_PURPOSE", "Mục đích không được hỗ trợ.");
        var consent = new Consent
        {
            UserId = actor.UserId,
            Purpose = purpose,
            PolicyVersion = Guard.Text(version, "Phiên bản", 80),
            Granted = granted
        };
        database.Consents.Add(consent);
        operations.RecordAudit("ConsentChanged", consent);
        await database.SaveChangesAsync(cancellationToken);
        return consent;
    }

    public Task<List<Address>> AddressesAsync(CancellationToken cancellationToken) => database.Addresses.AsNoTracking().Where(x => x.UserId == actor.UserId).OrderByDescending(x => x.IsDefault).ToListAsync(cancellationToken);

    public async Task<Address> SaveAddressAsync(Guid? id, AddressInput request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        user.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        var a = id.HasValue ? Guard.Found(await database.Addresses.SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor.UserId, cancellationToken)) : new Address
        {
            UserId = actor.UserId
        };
        if (id.HasValue)
        {
            Guard.Version(a, request.Version ?? Guid.Empty);
        }

        a.Recipient = Guard.Text(request.Recipient, "Người nhận", 100);
        a.Phone = ContactValidation.Phone(request.Phone);
        a.FullAddress = Guard.Text(request.FullAddress, "Địa chỉ", 500);
        a.IsDefault = request.IsDefault;
        if (request.IsDefault)
        {
            foreach (var old in await database.Addresses.Where(x => x.UserId == actor.UserId && x.IsDefault && x.Id != a.Id).ToListAsync(cancellationToken))
            {
                old.IsDefault = false;
            }
        }

        if (!id.HasValue)
        {
            database.Addresses.Add(a);
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return a;
    }

    public async Task RemoveAddressAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        var a = Guard.Found(await database.Addresses.SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor.UserId, cancellationToken));
        Guard.Version(a, version);
        database.Addresses.Remove(a);
        await database.SaveChangesAsync(cancellationToken);
    }

    public Task<Paged<DataRequest>> RequestsAsync(PageRequest pagination, CancellationToken cancellationToken) => database.DataRequests.AsNoTracking().Where(x => x.UserId == actor.UserId).OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
        .PageAsync(pagination, cancellationToken);

    public async Task<DataRequest> RequestAsync(string kind, string note, CancellationToken cancellationToken)
    {
        Guard.Against(kind is not ("Export" or "Correction" or "Erasure" or "CloseAccount"), "INVALID_KIND", "Loại yêu cầu không hợp lệ.");
        var r = new DataRequest
        {
            UserId = actor.UserId,
            Kind = kind,
            Note = Guard.Text(note, "Nội dung", 2000, false)
        };
        database.DataRequests.Add(r);
        operations.RecordAudit("DataRequestCreated", r);
        await database.SaveChangesAsync(cancellationToken);
        return r;
    }

    public async Task<Favorite> FavoriteAsync(string kind, Guid targetId, CancellationToken cancellationToken)
    {
        var exists = kind switch
        {
            "Product" => await database.Products.AnyAsync(product => product.Id == targetId && product.Active && product.Published, cancellationToken),
            "Clinic" => await database.Clinics.AnyAsync(clinic => clinic.Id == targetId && clinic.Active, cancellationToken),
            "Article" => await database.Articles.AnyAsync(article => article.Id == targetId && article.Published, cancellationToken),
            _ => false
        };
        Guard.Against(!exists, "NOT_FOUND", "Đối tượng không khả dụng.", 404);
        var f = await database.Favorites.SingleOrDefaultAsync(x => x.UserId == actor.UserId && x.Kind == kind && x.TargetId == targetId, cancellationToken);
        if (f != null)
        {
            return f;
        }

        f = new Favorite
        {
            UserId = actor.UserId,
            Kind = kind,
            TargetId = targetId
        };
        database.Favorites.Add(f);
        await database.SaveChangesAsync(cancellationToken);
        return f;
    }

    public Task<Paged<Favorite>> FavoritesAsync(PageRequest pagination, CancellationToken cancellationToken) => database.Favorites.AsNoTracking().Where(x => x.UserId == actor.UserId).OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
        .PageAsync(pagination, cancellationToken);

    public async Task RemoveFavoriteAsync(Guid id, CancellationToken cancellationToken)
    {
        var f = Guard.Found(await database.Favorites.SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor.UserId, cancellationToken));
        database.Favorites.Remove(f);
        await database.SaveChangesAsync(cancellationToken);
    }

    public Task<Paged<Notification>> NotificationsAsync(PageRequest pagination, CancellationToken cancellationToken) => database.Notifications.AsNoTracking().Where(notification => notification.UserId == actor.UserId).OrderByDescending(notification => notification.CreatedAt)
        .ThenBy(notification => notification.Id)
        .PageAsync(pagination, cancellationToken);

    public async Task ReadNotificationAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = Guard.Found(await database.Notifications.SingleOrDefaultAsync(notification => notification.Id == id && notification.UserId == actor.UserId, cancellationToken));
        notification.ReadAt ??= timeProvider.GetUtcNow().UtcDateTime;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<Review> ReviewAsync(
        string kind,
        Guid targetId,
        Guid eligibilityId,
        int rating,
        string comment,
        CancellationToken cancellationToken
    )
    {
        Guard.Against(rating < 1 || rating > 5, "INVALID_RATING", "Đánh giá từ 1 đến 5.");
        bool eligible = kind switch
        {
            "Product" => await (
                from l in database.OrderLines
                join o in database.Orders on l.OrderId equals o.Id
                where l.ProductId == targetId && o.Id == eligibilityId && o.UserId == actor.UserId
                && o.Status == OrderStatus.Completed
                select l.Id).AnyAsync(cancellationToken),
            "Clinic" => await database.Appointments.AnyAsync(
                appointment => appointment.Id == eligibilityId && appointment.ClinicId == targetId && appointment.UserId == actor.UserId
                && appointment.Status == AppointmentStatus.Completed,
                cancellationToken
            ),
            _ => false
        };
        Guard.Against(!eligible, "REVIEW_INELIGIBLE", "Chưa có giao dịch hoàn tất đủ điều kiện.", 403);
        Guard.Against(
            await database.Reviews.AnyAsync(x => x.UserId == actor.UserId && x.Kind == kind && x.EligibilityId == eligibilityId && x.TargetId == targetId, cancellationToken),
            "REVIEW_EXISTS",
            "Giao dịch đã được đánh giá.",
            409
        );
        var review = new Review
        {
            UserId = actor.UserId,
            Kind = kind,
            TargetId = targetId,
            EligibilityId = eligibilityId,
            Rating = rating,
            Comment = Guard.Text(comment, "Nội dung", 2000, false)
        };
        database.Reviews.Add(review);
        await database.SaveChangesAsync(cancellationToken);
        return review;
    }
}
