using System.Net.Mail;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record StaffInvitationInput(string Email, string Name, string Role, Guid[] ClinicIds);
public sealed record InvitationEnrollmentInput(string Token);
public sealed record InvitationEnrollment(string? Secret, string? Uri, bool RequiresMfa);
public sealed record InvitationAcceptInput(string Token, string Password, string? TotpCode);

public sealed class StaffInvitationService(IBboneDb database, IActor actor, ITokenIssuer tokens,
    IPasswordService passwords, ISecretCipher cipher, ITotp totp, ApplicationOperations operations, TimeProvider clock)
{
    public async Task<object> InviteAsync(StaffInvitationInput request, CancellationToken cancellationToken)
    {
        Guard.Against(!actor.Is(Roles.Admin), "FORBIDDEN", "Cần quyền quản trị.", 403);
        var email = Guard.Text(request.Email, "Email", 254).ToLowerInvariant();
        Guard.Against(!MailAddress.TryCreate(email, out var address) || address.Address != email, "INVALID_EMAIL", "Email không hợp lệ.");
        Guard.Against(!Roles.All.Contains(request.Role) || request.Role == Roles.Customer, "INVALID_ROLE", "Cần vai trò nội bộ.");
        Guard.Against(await database.Users.AnyAsync(x => x.Email == email, cancellationToken), "ACCOUNT_EXISTS", "Tài khoản đã tồn tại.", 409);
        var clinics = request.ClinicIds.Distinct().ToArray();
        Guard.Against(await database.Clinics.CountAsync(x => clinics.Contains(x.Id), cancellationToken) != clinics.Length,
            "INVALID_CLINIC", "Cơ sở không tồn tại.");
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var user = new User { Email = email, Name = Guard.Text(request.Name, "Họ tên", 100), Role = request.Role, Active = false };
        user.PasswordHash = passwords.Hash(user, tokens.RandomToken());
        database.Users.Add(user);
        foreach (var clinicId in clinics) database.ClinicGrants.Add(new ClinicGrant { UserId = user.Id, ClinicId = clinicId });
        var raw = tokens.RandomToken();
        database.IdentityTokens.Add(new IdentityToken { UserId = user.Id, Purpose = "Invite", TokenHash = tokens.Hash(raw), ExpiresAt = clock.GetUtcNow().UtcDateTime.AddHours(24) });
        operations.QueueIdentityMessage(user.Id, "Invite", raw);
        operations.RecordAudit("StaffInvited", user, request.Role);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new { user.Id, user.Email, user.Role, status = "InvitationPending" };
    }

    private async Task<(IdentityToken Token, User User)> ValidateAsync(string raw, CancellationToken cancellationToken)
    {
        var hash = tokens.Hash(Guard.Text(raw, "Mã mời", 1000));
        var token = Guard.Found(await database.IdentityTokens.SingleOrDefaultAsync(x => x.TokenHash == hash && x.Purpose == "Invite", cancellationToken));
        Guard.Against(token.UsedAt != null || token.ExpiresAt <= clock.GetUtcNow().UtcDateTime, "INVITATION_EXPIRED", "Mã mời hết hạn hoặc đã dùng.", 410);
        var user = Guard.Found(await database.Users.FindAsync([token.UserId], cancellationToken));
        Guard.Against(user.Active || user.Verified || user.Role == Roles.Customer || user.LockedUntil > clock.GetUtcNow().UtcDateTime,
            "INVITATION_UNAVAILABLE", "Không thể dùng mã mời này.", 409);
        return (token, user);
    }

    public async Task<InvitationEnrollment> EnrollAsync(InvitationEnrollmentInput request, CancellationToken cancellationToken)
    {
        var (_, user) = await ValidateAsync(request.Token, cancellationToken);
        if (user.Role == Roles.Admin) return new(null, null, false);
        if (user.MfaSecret.Length == 0) user.MfaSecret = cipher.Protect(totp.NewSecret());
        await database.SaveChangesAsync(cancellationToken);
        var secret = cipher.Unprotect(user.MfaSecret);
        return new(secret, "otpauth://totp/BBONE:" + Uri.EscapeDataString(user.Email) + "?secret=" + secret + "&issuer=BBONE&algorithm=SHA1&digits=6&period=30", true);
    }

    public async Task AcceptAsync(InvitationAcceptInput request, CancellationToken cancellationToken)
    {
        Guard.Against(request.Password.Length is < 16 or > 128, "INVALID_PASSWORD", "Mật khẩu nội bộ cần 16–128 ký tự.");
        var (token, user) = await ValidateAsync(request.Token, cancellationToken);
        if (user.Role != Roles.Admin && (user.MfaSecret.Length == 0 || request.TotpCode == null || !totp.Verify(cipher.Unprotect(user.MfaSecret), request.TotpCode, clock.GetUtcNow())))
        {
            user.FailedLogins++;
            if (user.FailedLogins >= 5) user.LockedUntil = clock.GetUtcNow().UtcDateTime.AddMinutes(15);
            await database.SaveChangesAsync(cancellationToken);
            throw new BusinessException("INVALID_TOTP", "Mã xác thực không hợp lệ.", 401);
        }
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        user.PasswordHash = passwords.Hash(user, request.Password);
        user.Active = true;
        user.Verified = true;
        user.MfaEnabled = user.Role != Roles.Admin;
        if (user.Role == Roles.Admin) user.MfaSecret = "";
        user.FailedLogins = 0;
        token.UsedAt = clock.GetUtcNow().UtcDateTime;
        operations.RecordAudit("StaffInvitationAccepted", user);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

