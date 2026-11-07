namespace Bbone.Api;

public sealed record RoleContextRequest(string Role);
public sealed record MfaStart(string Password);
public sealed record MfaConfirm(string Code);
public sealed record TokenRequest(string Token);
public sealed record EmailRequest(string Email);
public sealed record PasswordResetRequest(string Token, string Password);
public sealed record PasswordChangeRequest(string CurrentPassword, string NewPassword);
public sealed record ProfileRequest(string Name, string Phone, DateOnly? DateOfBirth, Guid Version);
