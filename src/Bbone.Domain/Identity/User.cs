namespace Bbone.Domain;

public sealed class User : Entity
{
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public bool PhoneVerified { get; set; }
    public string Phone { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Customer;
    public bool CanExport { get; set; }
    public bool Verified { get; set; }
    public bool Active { get; set; } = true;
    public bool MfaEnabled { get; set; }
    public string MfaSecret { get; set; } = "";
    public int FailedLogins { get; set; }
    public DateTime? LockedUntil { get; set; }
}

