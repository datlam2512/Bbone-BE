namespace Bbone.Application;

public sealed record RegisterRequest(string Email, string Password, string Name, string Phone, string TermsVersion);
public sealed record LoginRequest(string Email, string Password, string? TotpCode = null, string? RoleContext = null);
public sealed record TokenPair(string AccessToken, string RefreshToken, DateTime RefreshExpiresAt);
public sealed record UserView(
    Guid Id,
    string Email,
    string Name,
    string Phone,
    DateOnly? DateOfBirth,
    string Role,
    bool Verified,
    bool Active,
    bool CanExport,
    Guid Version
);
