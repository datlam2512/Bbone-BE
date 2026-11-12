using System.Net.Mail;
using Microsoft.Extensions.Options;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed class IdentityService(
    IBboneDb database,
    IActor actor,
    ApplicationOperations operations,
    ITokenIssuer tokens,
    IPasswordService passwords,
    TimeProvider timeProvider,
    ISecretCipher cipher,
    ITotp totp,
    IOptions<BusinessOptions> options
)
{
    public static UserView View(User user) => new(user.Id, user.Email, user.Name, user.Phone, user.DateOfBirth, user.Role, user.Verified, user.Active, user.CanExport, user.Version);

    static string Email(string value)
    {
        var s = Guard.Text(value, "Email", 254).ToLowerInvariant();
        Guard.Against(!MailAddress.TryCreate(s, out var address) || address.Address != s, "INVALID_EMAIL", "Email không hợp lệ.");
        return s;
    }

    static void Password(string value) => Guard.Against(string.IsNullOrEmpty(value) || value.Length < 12 || value.Length > 128, "INVALID_PASSWORD", "Mật khẩu phải từ 12 đến 128 ký tự.");

    public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = Email(request.Email);
        Password(request.Password);
        var terms = Guard.Text(request.TermsVersion, "Phiên bản điều khoản", 80);
        // Identical response for existing and new identities; delivery happens out of band.
        if (await database.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return;
        }

        var u = new User
        {
            Email = email,
            Name = Guard.Text(request.Name, "Họ tên", 100),
            Phone = ContactValidation.Phone(request.Phone)
        };
        u.PasswordHash = passwords.Hash(u, request.Password);
        database.Users.Add(u);
        database.Consents.Add(new Consent
            {
                UserId = u.Id,
                Purpose = "Terms",
                PolicyVersion = terms,
                Granted = true
            });
        await AddIdentityToken(u, "Verify", cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    async Task AddIdentityToken(User user, string purpose, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (await database.IdentityTokens.AnyAsync(
            identityToken => identityToken.UserId == user.Id && identityToken.Purpose == purpose
            && identityToken.CreatedAt > now.AddMinutes(-1)
            && identityToken.UsedAt == null,
            cancellationToken
        ))
        {
            return;
        }

        var raw = tokens.RandomToken();
        database.IdentityTokens.Add(new IdentityToken
            {
                UserId = user.Id,
                Purpose = purpose,
                TokenHash = tokens.Hash(raw),
                ExpiresAt = now.AddMinutes(purpose == "Verify" ? 60 : 15)
            });
        operations.QueueIdentityMessage(user.Id, purpose, raw);
    }

    public async Task RequestTokenAsync(string email, string purpose, CancellationToken cancellationToken)
    {
        var user = await database.Users.SingleOrDefaultAsync(user => user.Email == Email(email) && user.Active, cancellationToken);
        if (user is null)
        {
            return;
        }

        await AddIdentityToken(user, purpose, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task VerifyAsync(string token, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var identityToken = await GetToken(token, "Verify", cancellationToken);
        var user = Guard.Found(await database.Users.FindAsync([identityToken.UserId], cancellationToken));
        user.Verified = true;
        identityToken.UsedAt = timeProvider.GetUtcNow().UtcDateTime;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    async Task<IdentityToken> GetToken(string raw, string purpose, CancellationToken cancellationToken)
    {
        var hash = tokens.Hash(raw);
        var identityToken = await database.IdentityTokens.SingleOrDefaultAsync(identityToken => identityToken.TokenHash == hash && identityToken.Purpose == purpose, cancellationToken);
        Guard.Against(
            identityToken is null || identityToken.UsedAt != null
            || identityToken.ExpiresAt <= timeProvider.GetUtcNow().UtcDateTime,
            "INVALID_TOKEN",
            "Mã không hợp lệ hoặc đã hết hạn."
        );
        return identityToken!;
    }

    public async Task ResetAsync(string token, string password, CancellationToken cancellationToken)
    {
        Password(password);
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var identityToken = await GetToken(token, "Reset", cancellationToken);
        var user = Guard.Found(await database.Users.FindAsync([identityToken.UserId], cancellationToken));
        user.PasswordHash = passwords.Hash(user, password);
        identityToken.UsedAt = timeProvider.GetUtcNow().UtcDateTime;
        user.FailedLogins = 0;
        user.LockedUntil = null;
        await RevokeAll(user.Id, cancellationToken);
        operations.RecordAudit("PasswordReset", user);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<TokenPair> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = Email(request.Email);
        var user = await database.Users.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (user is null)
        {
            passwords.Verify(withHash(), request.Password);
            throw new BusinessException("INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.", 401);
        }

        Guard.Against(user.LockedUntil > now, "INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.", 401);
        if (!passwords.Verify(user, request.Password) || !user.Active)
        {
            user.FailedLogins++;
            if (user.FailedLogins >= 5)
            {
                user.LockedUntil = now.AddMinutes(15);
            }

            await database.SaveChangesAsync(cancellationToken);
            throw new BusinessException("INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.", 401);
        }

        Guard.Against(!user.Verified, "VERIFY_REQUIRED", "Vui lòng xác minh tài khoản.", 403);
        var context = request.RoleContext ?? user.Role;
        Guard.Against(context != user.Role && !await database.UserRoles.AnyAsync(x => x.UserId == user.Id && x.Role == context, cancellationToken), "INVALID_ROLE_CONTEXT", "Vai trò không thuộc tài khoản.", 403);
        var requiresMfa = options.Value.RequireMfaForPrivilegedUsers && context != Roles.Customer && user.Role != Roles.Admin && context != Roles.Admin;
        if (user.Role == Roles.Admin || context == Roles.Admin)
        {
            user.MfaEnabled = false;
            user.MfaSecret = "";
        }
        else if (user.MfaEnabled)
        {
            if (request.TotpCode == null) throw new BusinessException("MFA_REQUIRED", "Vui lòng nhập mã xác thực.", 403);
            if (!totp.Verify(cipher.Unprotect(user.MfaSecret), request.TotpCode, timeProvider.GetUtcNow()))
            {
                user.FailedLogins++;
                if (user.FailedLogins >= 5)
                {
                    user.LockedUntil = now.AddMinutes(15);
                }

                await database.SaveChangesAsync(cancellationToken);
                throw new BusinessException("INVALID_CREDENTIALS", "Thông tin xác thực không hợp lệ.", 401);
            }
        }
        Guard.Against(
            requiresMfa && !user.MfaEnabled,
            "MFA_ENROLLMENT_REQUIRED",
            "Tài khoản nội bộ cần được cấp MFA trước khi đăng nhập.",
            403
        );
        user.FailedLogins = 0;
        user.LockedUntil = null;
        var result = Issue(user, context);
        operations.RecordAudit("Login", user);
        await database.SaveChangesAsync(cancellationToken);
        return result;
        User withHash()
        {
            var d = new User();
            d.PasswordHash = passwords.Hash(d, "nonexistent-account-timing-guard");
            return d;
        }
    }

    TokenPair Issue(User user, string? roleContext = null)
    {
        var raw = tokens.RandomToken();
        var session = new Session
        {
            UserId = user.Id,
            RoleContext = roleContext ?? user.Role,
            RefreshHash = tokens.Hash(raw),
            ExpiresAt = timeProvider.GetUtcNow().UtcDateTime.AddDays(14)
        };
        database.Sessions.Add(session);
        return new(tokens.AccessToken(user, session), raw, session.ExpiresAt);
    }

    // Browser refresh rotates the secret on the same session, so concurrent tabs keep valid access tokens.
    public async Task<TokenPair> RefreshBrowserAsync(string raw, CancellationToken cancellationToken)
    {
        var hash = tokens.Hash(raw);
        var session = await database.Sessions.SingleOrDefaultAsync(x => x.RefreshHash == hash, cancellationToken);
        Guard.Against(session == null || session.RevokedAt != null || session.ExpiresAt <= timeProvider.GetUtcNow().UtcDateTime,
            "INVALID_SESSION", "Phiên đăng nhập đã hết hạn.", 401);
        var user = Guard.Found(await database.Users.FindAsync([session!.UserId], cancellationToken));
        Guard.Against(!user.Active || !user.Verified, "INVALID_SESSION", "Phiên đăng nhập không còn hợp lệ.", 401);
        var rawNext = tokens.RandomToken();
        session.RefreshHash = tokens.Hash(rawNext);
        await database.SaveChangesAsync(cancellationToken);
        return new(tokens.AccessToken(user, session), rawNext, session.ExpiresAt);
    }

    public async Task LogoutBrowserAsync(string? raw, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(raw)) return;
        var hash = tokens.Hash(raw);
        var session = await database.Sessions.SingleOrDefaultAsync(x => x.RefreshHash == hash, cancellationToken);
        if (session == null || session.RevokedAt != null) return;
        session.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<TokenPair> RefreshAsync(string raw, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var hash = tokens.Hash(raw);
        var session = await database.Sessions.SingleOrDefaultAsync(session => session.RefreshHash == hash, cancellationToken);
        Guard.Against(
            session is null || session.RevokedAt != null || session.ExpiresAt <= timeProvider.GetUtcNow().UtcDateTime,
            "INVALID_SESSION",
            "Phiên không hợp lệ.",
            401
        );
        var user = Guard.Found(await database.Users.FindAsync([session!.UserId], cancellationToken));
        Guard.Against(!user.Active || !user.Verified, "INVALID_SESSION", "Phiên không hợp lệ.", 401);
        session.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
        var pair = Issue(user, session.RoleContext.Length == 0 ? user.Role : session.RoleContext);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return pair;
    }

    async Task RevokeAll(Guid id, CancellationToken cancellationToken)
    {
        foreach (var s in await database.Sessions.Where(session => session.UserId == id && session.RevokedAt == null).ToListAsync(cancellationToken))
        {
            s.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
        }
    }

    public async Task LogoutAsync(bool all, CancellationToken cancellationToken)
    {
        if (all)
        {
            await RevokeAll(actor.UserId, cancellationToken);
        }
        else
        {
            var session = await database.Sessions.FindAsync([actor.SessionId], cancellationToken);
            if (session != null)
            {
                session.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
            }
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(string current, string password, CancellationToken cancellationToken)
    {
        Password(password);
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        Guard.Against(!passwords.Verify(user, current), "INVALID_CREDENTIALS", "Mật khẩu hiện tại không đúng.", 401);
        user.PasswordHash = passwords.Hash(user, password);
        await RevokeAll(user.Id, cancellationToken);
        operations.RecordAudit("PasswordChanged", user);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<string[]> RolesAsync(CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        return (await database.UserRoles.Where(x => x.UserId == user.Id).Select(x => x.Role).ToListAsync(cancellationToken)).Append(user.Role)
            .Distinct()
            .ToArray();
    }

    public async Task<TokenPair> SwitchRoleAsync(string role, CancellationToken cancellationToken)
    {
        Guard.Against(!(await RolesAsync(cancellationToken)).Contains(role), "INVALID_ROLE_CONTEXT", "Vai trò không thuộc tài khoản.", 403);
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        Guard.Against(
            role != Roles.Customer && role != Roles.Admin && user.Role != Roles.Admin && options.Value.RequireMfaForPrivilegedUsers && !user.MfaEnabled,
            "MFA_REQUIRED",
            "Cần bật MFA trước khi dùng quyền nội bộ.",
            403
        );
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var old = Guard.Found(await database.Sessions.FindAsync([actor.SessionId], cancellationToken));
        old.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
        var pair = Issue(user, role);
        operations.RecordAudit("RoleContextChanged", user, role);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return pair;
    }

    public async Task<object> BeginMfaAsync(string password, CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        Guard.Against(user.Role == Roles.Admin || actor.Is(Roles.Admin), "MFA_NOT_REQUIRED", "Tài khoản quản trị không cần MFA.", 409);
        Guard.Against(user.MfaEnabled, "MFA_ALREADY_ENABLED", "MFA đã bật.", 409);
        Guard.Against(!passwords.Verify(user, password), "INVALID_CREDENTIALS", "Xác thực không hợp lệ.", 401);
        var secret = totp.NewSecret();
        user.MfaSecret = cipher.Protect(secret);
        operations.RecordAudit("MfaEnrollmentStarted", user);
        await database.SaveChangesAsync(cancellationToken);
        return new
        {
            secret,
            uri = "otpauth://totp/BBONE:" + Uri.EscapeDataString(user.Email) + "?secret=" + secret + "&issuer=BBONE&algorithm=SHA1&digits=6&period=30"
        };
    }

    public async Task ConfirmMfaAsync(string code, CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        Guard.Against(user.Role == Roles.Admin || actor.Is(Roles.Admin), "MFA_NOT_REQUIRED", "Tài khoản quản trị không cần MFA.", 409);
        Guard.Against(
            user.MfaEnabled || user.MfaSecret.Length == 0
            || !totp.Verify(cipher.Unprotect(user.MfaSecret), code, timeProvider.GetUtcNow()),
            "INVALID_MFA",
            "Mã MFA không hợp lệ."
        );
        user.MfaEnabled = true;
        await RevokeAll(user.Id, cancellationToken);
        operations.RecordAudit("MfaEnabled", user);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserView> MeAsync(CancellationToken cancellationToken)
    {
        var profile = await database.Users.AsNoTracking().Where(user => user.Id == actor.UserId).Select(user => new UserView(user.Id, user.Email, user.Name, user.Phone, user.DateOfBirth, user.Role, user.Verified, user.Active, user.CanExport, user.Version))
            .SingleOrDefaultAsync(cancellationToken);
        return Guard.Found(profile);
    }

    public async Task<UserView> UpdateAsync(string name, string phone, DateOnly? dob, Guid version, CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        Guard.Version(user, version);
        Guard.Against(dob > DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime), "INVALID_BIRTH_DATE", "Ngày sinh không hợp lệ.");
        user.Name = Guard.Text(name, "Họ tên", 100);
        Guard.Against(phone != user.Phone, "CONTACT_VERIFICATION_REQUIRED", "Đổi số liên hệ cần quy trình xác minh; không cho sửa trực tiếp.");
        user.DateOfBirth = dob;
        operations.RecordAudit("ProfileUpdated", user);
        await database.SaveChangesAsync(cancellationToken);
        return View(user);
    }
}
