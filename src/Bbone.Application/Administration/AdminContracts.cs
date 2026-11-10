namespace Bbone.Application;

public sealed record UserAdminInput(
    string Role,
    bool Active,
    Guid Version,
    Guid[] ClinicIds,
    string[]? AdditionalRoles = null,
    bool CanExport = false
);
public sealed record CouponInput(string Code, long Discount, long MinimumSubtotal, int Limit, DateTime ExpiresAt);

public sealed record CouponStateInput(Guid Version, bool Active);
