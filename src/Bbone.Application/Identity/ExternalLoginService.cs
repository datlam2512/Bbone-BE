using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Application;

public sealed record ExternalLoginInput(Guid ChallengeId, string Nonce, string IdToken, string TermsVersion);
public sealed record ExternalLinkInput(Guid ChallengeId, string Nonce, string IdToken, string Password, string? TotpCode);

public sealed class ExternalLoginService(IBboneDb database, IActor actor, IExternalIdentityVerifier verifier,
    ITokenIssuer tokens, IPasswordService passwords, ISecretCipher cipher, ITotp totp,
    ApplicationOperations operations, TimeProvider clock)
{
    public async Task<object> ChallengeAsync(string provider, bool link, CancellationToken cancellationToken)
    {
        Guard.Against(!verifier.Available(provider), "EXTERNAL_LOGIN_NOT_CONFIGURED", "Nhà cung cấp chưa được cấu hình.", 503);
        var nonce = tokens.RandomToken();
        var challenge = new ExternalChallenge { Provider = provider, NonceHash = tokens.Hash(nonce),
            UserId = link ? actor.UserId : null, ExpiresAt = clock.GetUtcNow().UtcDateTime.AddMinutes(5) };
        database.ExternalChallenges.Add(challenge);
        await database.SaveChangesAsync(cancellationToken);
        return new { challenge.Id, nonce, providerNonce = provider == "apple" ? challenge.NonceHash.ToLowerInvariant() : nonce, challenge.ExpiresAt };
    }

    private async Task<(ExternalChallenge Challenge, ExternalIdentityClaims Claims)> ValidateAsync(
        string provider, Guid id, string nonce, string token, bool link, CancellationToken cancellationToken)
    {
        var challenge = Guard.Found(await database.ExternalChallenges.SingleOrDefaultAsync(x => x.Id == id && x.Provider == provider, cancellationToken));
        Guard.Against(challenge.UsedAt != null || challenge.ExpiresAt <= clock.GetUtcNow().UtcDateTime ||
            challenge.NonceHash != tokens.Hash(nonce) || (link ? challenge.UserId != actor.UserId : challenge.UserId != null),
            "INVALID_CHALLENGE", "Phiên đăng nhập hết hạn hoặc không khớp.", 401);
        var claims = await verifier.VerifyAsync(provider, token, provider == "apple" ? challenge.NonceHash.ToLowerInvariant() : nonce, cancellationToken);
        return (challenge, claims);
    }

    public async Task<TokenPair> LoginAsync(string provider, ExternalLoginInput request, CancellationToken cancellationToken)
    {
        var (challenge, claims) = await ValidateAsync(provider, request.ChallengeId, request.Nonce, request.IdToken, false, cancellationToken);
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var identity = await database.ExternalIdentities.SingleOrDefaultAsync(x => x.Provider == provider && x.Subject == claims.Subject, cancellationToken);
        User user;
        if (identity != null) user = Guard.Found(await database.Users.FindAsync([identity.UserId], cancellationToken));
        else
        {
            Guard.Against(!claims.EmailVerified || string.IsNullOrWhiteSpace(claims.Email), "VERIFIED_EMAIL_REQUIRED", "Cần email được nhà cung cấp xác minh.", 403);
            var email = Guard.Text(claims.Email, "Email", 254).ToLowerInvariant();
            Guard.Against(await database.Users.AnyAsync(x => x.Email == email, cancellationToken), "ACCOUNT_LINK_REQUIRED",
                "Email đã tồn tại. Đăng nhập tài khoản hiện có rồi liên kết chủ động.", 409);
            user = new User { Email = email, Name = string.IsNullOrWhiteSpace(claims.Name) ? "BBONE Customer" : Guard.Text(claims.Name, "Họ tên", 100), Verified = true };
            user.PasswordHash = passwords.Hash(user, tokens.RandomToken());
            database.Users.Add(user);
            database.ExternalIdentities.Add(new ExternalIdentity { UserId = user.Id, Provider = provider, Subject = claims.Subject });
            database.Consents.Add(new Consent { UserId = user.Id, Purpose = "Terms", PolicyVersion = Guard.Text(request.TermsVersion, "Phiên bản điều khoản", 80), Granted = true });
        }
        Guard.Against(!user.Active || user.Role != Roles.Customer || user.MfaEnabled || user.LockedUntil > clock.GetUtcNow().UtcDateTime,
            "PASSWORD_LOGIN_REQUIRED", "Tài khoản này cần đăng nhập bằng mật khẩu và MFA.", 403);
        challenge.UsedAt = clock.GetUtcNow().UtcDateTime;
        var refresh = tokens.RandomToken();
        var session = new Session { UserId = user.Id, RoleContext = Roles.Customer, RefreshHash = tokens.Hash(refresh), ExpiresAt = clock.GetUtcNow().UtcDateTime.AddDays(14) };
        database.Sessions.Add(session);
        operations.RecordAudit("ExternalLogin", user, provider);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(tokens.AccessToken(user, session), refresh, session.ExpiresAt);
    }

    public async Task LinkAsync(string provider, ExternalLinkInput request, CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        Guard.Against(!passwords.Verify(user, request.Password) || (user.Role == Roles.Customer && user.MfaEnabled &&
            (request.TotpCode == null || !totp.Verify(cipher.Unprotect(user.MfaSecret), request.TotpCode, clock.GetUtcNow()))),
            "INVALID_CREDENTIALS", "Thông tin xác thực không hợp lệ.", 401);
        var (challenge, claims) = await ValidateAsync(provider, request.ChallengeId, request.Nonce, request.IdToken, true, cancellationToken);
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        Guard.Against(await database.ExternalIdentities.AnyAsync(x => x.Provider == provider && x.Subject == claims.Subject, cancellationToken),
            "IDENTITY_ALREADY_LINKED", "Định danh đã được liên kết.", 409);
        database.ExternalIdentities.Add(new ExternalIdentity { Provider = provider, Subject = claims.Subject, UserId = user.Id });
        challenge.UsedAt = clock.GetUtcNow().UtcDateTime;
        operations.RecordAudit("ExternalIdentityLinked", user, provider);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
    public async Task UnlinkAsync(string provider, Reauthentication request, CancellationToken cancellationToken)
    {
        var user = Guard.Found(await database.Users.FindAsync([actor.UserId], cancellationToken));
        // A known current password guarantees that removing this provider does not remove the last usable sign-in method.
        Guard.Against(user.LockedUntil > clock.GetUtcNow().UtcDateTime || !passwords.Verify(user, request.Password) ||
            (user.Role == Roles.Customer && user.MfaEnabled && (request.TotpCode == null || !totp.Verify(cipher.Unprotect(user.MfaSecret), request.TotpCode, clock.GetUtcNow()))),
            "REAUTHENTICATION_REQUIRED", "Cần xác thực mật khẩu hiện tại/MFA; nếu chưa có mật khẩu hãy khôi phục trước.", 401);
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);
        var identities = await database.ExternalIdentities.Where(x => x.UserId == actor.UserId && x.Provider == provider).ToListAsync(cancellationToken);
        Guard.Against(identities.Count == 0, "NOT_FOUND", "Chưa liên kết nhà cung cấp.", 404);
        database.ExternalIdentities.RemoveRange(identities);
        foreach (var session in await database.Sessions.Where(x => x.UserId == actor.UserId && x.RevokedAt == null).ToListAsync(cancellationToken))
            session.RevokedAt = clock.GetUtcNow().UtcDateTime;
        operations.RecordAudit("ExternalIdentityUnlinked", user, provider);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

