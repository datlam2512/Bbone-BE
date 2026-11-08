namespace Bbone.Application;

public sealed record Reauthentication(string Password, string? TotpCode);
public sealed record ContactChangeInput(string Kind, string Value, string Password, string? TotpCode);
public sealed record ContactConfirmInput(string Token);
public sealed record SelfHealthInput(string Allergies, string Conditions, string Medications, string Note, Guid? Version);
public sealed record PreferenceInput(bool Email, bool Push, bool Sms, bool Marketing, string PolicyVersion, Guid? Version);
public sealed record DeviceInput(string Platform, string Token);
public sealed record CloseAccountInput(string Password, string? TotpCode, string Reason);
