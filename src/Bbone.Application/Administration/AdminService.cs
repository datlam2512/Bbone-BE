using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class AdminService(IBboneDb database, IActor actor, ApplicationOperations operations, TimeProvider timeProvider)
{
    public async Task<Paged<UserView>> UsersAsync(string? search, PageRequest pagination, CancellationToken cancellationToken)
    {
        var q = database.Users.AsNoTracking();
        if (search != null)
        {
            var s = search.Trim().ToLower();
            q = q.Where(user => user.Name.ToLower().Contains(s) || user.Email.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        return new(
            (await q.OrderBy(user => user.CreatedAt).ThenBy(user => user.Id).Skip(pagination.Offset).Take(pagination.Limit).ToListAsync(cancellationToken)).Select(IdentityService.View)
                .ToList(),
            total,
            pagination.Page,
            pagination.Limit
        );
    }

    public async Task<object> UserAccessAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken));
        return new { User = IdentityService.View(user),
            ClinicIds = await database.ClinicGrants.Where(x => x.UserId == id).Select(x => x.ClinicId).ToArrayAsync(cancellationToken),
            AdditionalRoles = await database.UserRoles.Where(x => x.UserId == id).Select(x => x.Role).ToArrayAsync(cancellationToken) };
    }

    public async Task<UserView> UpdateUserAsync(Guid id, UserAdminInput request, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var user = Guard.Found(await database.Users.FindAsync([id], cancellationToken));
        Guard.Version(user, request.Version);
        Guard.Against(!Roles.All.Contains(request.Role), "INVALID_ROLE", "Vai trò không hợp lệ.");
        Guard.Against(id == actor.UserId, "SELF_PRIVILEGE_CHANGE", "Không được tự đổi quyền hoặc khóa tài khoản của mình.", 403);
        if (user.Role == Roles.Admin && (!request.Active || request.Role != Roles.Admin))
        {
            Guard.Against(
                await database.Users.CountAsync(user => user.Role == Roles.Admin && user.Active, cancellationToken) <= 1,
                "LAST_ADMIN",
                "Không được vô hiệu hóa quản trị cuối.",
                409
            );
        }

        Guard.Against(request.ClinicIds.Length > 100, "TOO_MANY_CLINICS", "Tối đa 100 cơ sở mỗi tài khoản.");
        var before = new { user.Role, user.Active, user.CanExport,
            Clinics = await database.ClinicGrants.Where(x => x.UserId == id).Select(x => x.ClinicId).ToArrayAsync(cancellationToken),
            Roles = await database.UserRoles.Where(x => x.UserId == id).Select(x => x.Role).ToArrayAsync(cancellationToken) };
        var clinics = request.ClinicIds.Distinct().ToArray();
        Guard.Against(
            await database.Clinics.CountAsync(clinic => clinics.Contains(clinic.Id), cancellationToken) != clinics.Length,
            "INVALID_CLINIC",
            "Có cơ sở không tồn tại."
        );
        var additional = (request.AdditionalRoles ?? []).Distinct().Where(x => x != request.Role).ToArray();
        Guard.Against(additional.Any(x => !Roles.All.Contains(x)), "INVALID_ROLE", "Có vai trò không hợp lệ.");
        database.UserRoles.RemoveRange(await database.UserRoles.Where(x => x.UserId == id).ToListAsync(cancellationToken));
        foreach (var role in additional)
        {
            database.UserRoles.Add(new UserRole
                {
                    UserId = id,
                    Role = role
                });
        }

        user.Role = request.Role;
        if (user.Role == Roles.Admin)
        {
            user.MfaEnabled = false;
            user.MfaSecret = "";
        }
        user.Active = request.Active;
        user.CanExport = request.CanExport;
        database.ClinicGrants.RemoveRange(await database.ClinicGrants.Where(x => x.UserId == id).ToListAsync(cancellationToken));
        foreach (var c in clinics)
        {
            database.ClinicGrants.Add(new ClinicGrant
                {
                    UserId = id,
                    ClinicId = c
                });
        }

        foreach (var session in await database.Sessions.Where(session => session.UserId == id && session.RevokedAt == null).ToListAsync(cancellationToken))
        {
            session.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
        }

        operations.RecordAudit("UserAccessChanged", user, before: before, after: new { user.Role, user.Active, user.CanExport, Clinics = clinics, Roles = additional });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return IdentityService.View(user);
    }

    // Published coupon values remain immutable; disabling only prevents future redemption.
    public async Task<Coupon> SetCouponStateAsync(Guid id, CouponStateInput request, CancellationToken cancellationToken)
    {
        var coupon = Guard.Found(await database.Coupons.FindAsync([id], cancellationToken));
        Guard.Version(coupon, request.Version);
        coupon.Active = request.Active;
        operations.RecordAudit(request.Active ? "CouponEnabled" : "CouponDisabled", coupon);
        await database.SaveChangesAsync(cancellationToken);
        return coupon;
    }

    public async Task<Coupon> CreateCouponAsync(CouponInput request, CancellationToken cancellationToken)
    {
        Guard.Money(request.Discount);
        Guard.Money(request.MinimumSubtotal);
        RequestDates.RequireUtc(request.ExpiresAt);
        Guard.Against(request.Limit < 1 || request.ExpiresAt <= timeProvider.GetUtcNow().UtcDateTime, "INVALID_COUPON", "Hạn mức/thời hạn không hợp lệ.");
        var coupon = new Coupon
        {
            Code = Guard.Text(request.Code, "Mã", 80).ToUpperInvariant(),
            Discount = request.Discount,
            MinimumSubtotal = request.MinimumSubtotal,
            Limit = request.Limit,
            ExpiresAt = request.ExpiresAt
        };
        database.Coupons.Add(coupon);
        operations.RecordAudit("CouponCreated", coupon);
        await database.SaveChangesAsync(cancellationToken);
        return coupon;
    }

    public Task<Paged<AuditEvent>> AuditAsync(string? type, Guid? id, PageRequest pagination, CancellationToken cancellationToken)
    {
        var q = database.AuditEvents.AsNoTracking();
        if (type != null)
        {
            q = q.Where(x => x.EntityType == type);
        }

        if (id.HasValue)
        {
            q = q.Where(x => x.EntityId == id);
        }

        return q.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).PageAsync(pagination, cancellationToken);
    }

    public async Task<object> OutboxAsync(PageRequest pagination, CancellationToken cancellationToken)
    {
        var q = database.OutboxMessages.AsNoTracking().Where(x => x.Status == "NeedsReview" || x.Status == "Pending");
        return new
        {
            items = await q.OrderBy(x => x.CreatedAt).Skip(pagination.Offset).Take(pagination.Limit).Select(x => new
                {
                    x.Id,
                    x.Kind,
                    x.Status,
                    x.Attempts,
                    x.LastError,
                    x.CreatedAt,
                    x.NextAttemptAt,
                    x.Version
                })
                .ToListAsync(cancellationToken),
            total = await q.CountAsync(cancellationToken)
        };
    }

    public async Task RetryJobAsync(Guid id, Guid version, CancellationToken cancellationToken)
    {
        var j = Guard.Found(await database.OutboxMessages.FindAsync([id], cancellationToken));
        Guard.Version(j, version);
        Guard.Against(
            j.Status != "NeedsReview" || j.Kind is "Reconciliation" or "DeliveryConflict",
            "REQUIRES_RESOLUTION",
            "Cần giải quyết nghiệp vụ, không retry tự động.",
            409
        );
        j.Status = "Pending";
        j.NextAttemptAt = null;
        j.Attempts = 0;
        operations.RecordAudit("OutboxRetry", j);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<object> DashboardAsync(Guid? clinicId, DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        RequestDates.RequireUtc(from);
        RequestDates.RequireUtc(to);
        Guard.Against(to <= from || to - from > TimeSpan.FromDays(366), "INVALID_RANGE", "Khoảng báo cáo không hợp lệ.");
        var a = database.Appointments.AsNoTracking().Where(appointment => appointment.CreatedAt >= from && appointment.CreatedAt < to);
        if (clinicId.HasValue)
        {
            await actor.RequireClinicAsync(clinicId.Value, cancellationToken);
            a = a.Where(appointment => appointment.ClinicId == clinicId);
        }
        else if (!actor.Is(Roles.Admin))
        {
            var ids = database.ClinicGrants.Where(x => x.UserId == actor.UserId).Select(x => x.ClinicId);
            a = a.Where(appointment => ids.Contains(appointment.ClinicId));
        }

        var appointmentCounts = await a.GroupBy(appointment => appointment.Status).Select(g => new
            {
                status = g.Key,
                count = g.Count()
            }).ToListAsync(cancellationToken);
        if (!actor.Is(Roles.Admin, Roles.Finance))
        {
            return new
            {
                asOf = timeProvider.GetUtcNow(),
                appointments = appointmentCounts
            };
        }

        var orders = database.Orders.AsNoTracking().Where(order => order.CreatedAt >= from && order.CreatedAt < to);
        var appointmentDays = await a.GroupBy(appointment => appointment.CreatedAt.AddHours(7).Date)
            .Select(group => new { date = group.Key, count = group.Count() }).ToListAsync(cancellationToken);
        var orderDays = clinicId.HasValue ? null : await orders.GroupBy(order => order.CreatedAt.AddHours(7).Date)
            .Select(group => new { date = group.Key, count = group.Count() }).ToListAsync(cancellationToken);

        return new
        {
            asOf = timeProvider.GetUtcNow(),
            appointments = appointmentCounts,
            appointmentDays,
            orderDays,
            users = clinicId.HasValue ? (int?)null : await database.Users.CountAsync(user => user.Role == Roles.Customer && user.Active, cancellationToken),
            orders = orderDays?.Sum(day => day.count),
            collected = clinicId.HasValue ? (long?)null : await database.Payments.Where(payment => payment.CreatedAt >= from && payment.CreatedAt < to
                && (payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.PartiallyRefunded
                    || payment.Status == PaymentStatus.Refunded))
                .SumAsync(payment => (long?)payment.Amount, cancellationToken) ?? 0,
            refunded = clinicId.HasValue ? (long?)null : await database.Refunds.Where(refund => refund.UpdatedAt >= from && refund.UpdatedAt < to && refund.Status == RefundStatus.Succeeded)
                .SumAsync(refund => (long?)refund.Amount, cancellationToken) ?? 0,
            shipments = clinicId.HasValue ? null : await database.Shipments.Where(shipment => shipment.CreatedAt >= from && shipment.CreatedAt < to).GroupBy(shipment => shipment.Status)
                .Select(g => new
                    {
                        status = g.Key,
                        count = g.Count()
                    })
                .ToListAsync(cancellationToken)
        };
    }

    public async Task<Review> ModerateAsync(Guid id, Guid version, bool published, CancellationToken cancellationToken)
    {
        var r = Guard.Found(await database.Reviews.FindAsync([id], cancellationToken));
        Guard.Version(r, version);
        r.Published = published;
        operations.RecordAudit("ReviewModerated", r);
        await database.SaveChangesAsync(cancellationToken);
        return r;
    }

    public async Task<object> ReviewsAsync(string kind, Guid target, PageRequest pagination, CancellationToken cancellationToken)
    {
        var q = database.Reviews.AsNoTracking().Where(x => x.Kind == kind && x.TargetId == target && x.Published);
        var count = await q.CountAsync(cancellationToken);
        return new
        {
            average = count == 0 ? (double?)null : await q.AverageAsync(x => x.Rating, cancellationToken),
            count,
            items = await q.OrderByDescending(x => x.CreatedAt).Skip(pagination.Offset).Take(pagination.Limit).Select(x => new
                {
                    x.Id,
                    x.Rating,
                    x.Comment,
                    x.CreatedAt
                })
                .ToListAsync(cancellationToken)
        };
    }

    public async Task<DataRequest> HandleRequestAsync(Guid id, Guid version, string status, string note, CancellationToken cancellationToken)
    {
        var r = Guard.Found(await database.DataRequests.FindAsync([id], cancellationToken));
        Guard.Version(r, version);
        Guard.Against(status is not ("Verified" or "InProgress" or "Completed" or "Rejected"), "INVALID_STATUS", "Trạng thái không hợp lệ.");
        var allowed = (r.Status, status) switch
        {
            ("Requested", "Verified" or "Rejected") => true,
            ("Verified", "InProgress" or "Rejected") => true,
            ("InProgress", "Completed" or "Rejected") => true,
            _ => false
        };
        Guard.Against(!allowed, "INVALID_TRANSITION", "Trạng thái yêu cầu không hợp lệ.", 409);
        r.Status = status;
        r.AssignedTo = actor.UserId;
        operations.RecordAudit("DataRequest" + status, r, Guard.Text(note, "Kết quả xử lý", 1000));
        await database.SaveChangesAsync(cancellationToken);
        return r;
    }
}

