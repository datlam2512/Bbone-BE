using System.Net.Mail;
using Bbone.Domain;
using Microsoft.EntityFrameworkCore;
namespace Bbone.Application;

public sealed record RegisterRequest(string Email, string Password, string Name, string Phone, string TermsVersion);
public sealed record LoginRequest(string Email, string Password);
public sealed record TokenPair(string AccessToken, string RefreshToken, DateTime RefreshExpiresAt);
public sealed record UserView(Guid Id, string Email, string Name, string Phone, DateOnly? DateOfBirth, string Role, bool Verified, bool Active, Guid Version);
public sealed class IdentityService(IBboneDb db, IActor actor, Operations ops, ITokenIssuer tokens, IPasswordService passwords, TimeProvider clock)
{
    public static UserView View(User u) => new(u.Id, u.Email, u.Name, u.Phone, u.DateOfBirth, u.Role, u.Verified, u.Active, u.Version);
    static string Email(string value) { var s = Guard.Text(value, "Email", 254).ToLowerInvariant(); Guard.Against(!MailAddress.TryCreate(s, out var address) || address.Address != s, "INVALID_EMAIL", "Email không hợp lệ."); return s; }
    static void Password(string value) => Guard.Against(value.Length < 12 || value.Length > 128, "INVALID_PASSWORD", "Mật khẩu phải từ 12 đến 128 ký tự.");
    public async Task RegisterAsync(RegisterRequest r, CancellationToken ct)
    {
        var email = Email(r.Email); Password(r.Password); var terms = Guard.Text(r.TermsVersion, "Phiên bản điều khoản", 80);
        // Identical response for existing and new identities; delivery happens out of band.
        if (await db.Users.AnyAsync(x => x.Email == email, ct)) return;
        var u = new User { Email = email, Name = Guard.Text(r.Name, "Họ tên", 100), Phone = Guard.Text(r.Phone, "Số điện thoại", 30) }; u.PasswordHash = passwords.Hash(u, r.Password);
        db.Users.Add(u); db.Consents.Add(new Consent { UserId = u.Id, Purpose = "Terms", PolicyVersion = terms, Granted = true });
        await AddIdentityToken(u, "Verify", ct); await db.SaveChangesAsync(ct);
    }
    async Task AddIdentityToken(User u, string purpose, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (await db.IdentityTokens.AnyAsync(x => x.UserId == u.Id && x.Purpose == purpose && x.CreatedAt > now.AddMinutes(-1) && x.UsedAt == null, ct)) return;
        var raw = tokens.RandomToken(); db.IdentityTokens.Add(new IdentityToken { UserId = u.Id, Purpose = purpose, TokenHash = tokens.Hash(raw), ExpiresAt = now.AddMinutes(purpose == "Verify" ? 60 : 15) }); ops.QueueIdentity(u.Id, purpose, raw);
    }
    public async Task RequestTokenAsync(string email, string purpose, CancellationToken ct)
    { var u = await db.Users.SingleOrDefaultAsync(x => x.Email == Email(email) && x.Active, ct); if (u is null) return; await AddIdentityToken(u, purpose, ct); await db.SaveChangesAsync(ct); }
    public async Task VerifyAsync(string token, CancellationToken ct)
    {
        await using var tx = await db.BeginTransactionAsync(ct); var t = await GetToken(token, "Verify", ct); var u = Guard.Found(await db.Users.FindAsync([t.UserId], ct)); u.Verified = true; t.UsedAt = clock.GetUtcNow().UtcDateTime; await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    async Task<IdentityToken> GetToken(string raw, string purpose, CancellationToken ct)
    { var hash = tokens.Hash(raw); var t = await db.IdentityTokens.SingleOrDefaultAsync(x => x.TokenHash == hash && x.Purpose == purpose, ct); Guard.Against(t is null || t.UsedAt != null || t.ExpiresAt <= clock.GetUtcNow().UtcDateTime, "INVALID_TOKEN", "Mã không hợp lệ hoặc đã hết hạn."); return t!; }
    public async Task ResetAsync(string token, string password, CancellationToken ct)
    { Password(password); await using var tx = await db.BeginTransactionAsync(ct); var t = await GetToken(token, "Reset", ct); var u = Guard.Found(await db.Users.FindAsync([t.UserId], ct)); u.PasswordHash = passwords.Hash(u, password); t.UsedAt = clock.GetUtcNow().UtcDateTime; u.FailedLogins = 0; u.LockedUntil = null; await RevokeAll(u.Id, ct); ops.Audit("PasswordReset", u); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
    public async Task<TokenPair> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        var email = Email(r.Email); var u = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct); var now = clock.GetUtcNow().UtcDateTime;
        if (u is null) { passwords.Verify(withHash(), r.Password); throw new BusinessException("INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.", 401); }
        Guard.Against(u.LockedUntil > now, "INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.", 401);
        if (!passwords.Verify(u, r.Password) || !u.Active) { u.FailedLogins++; if (u.FailedLogins >= 5) u.LockedUntil = now.AddMinutes(15); await db.SaveChangesAsync(ct); throw new BusinessException("INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.", 401); }
        Guard.Against(!u.Verified, "VERIFY_REQUIRED", "Vui lòng xác minh tài khoản.", 403);
        u.FailedLogins = 0; u.LockedUntil = null; var result = Issue(u); ops.Audit("Login", u); await db.SaveChangesAsync(ct); return result;
        User withHash() { var d = new User(); d.PasswordHash = passwords.Hash(d, "nonexistent-account-timing-guard"); return d; }
    }
    TokenPair Issue(User u)
    { var raw = tokens.RandomToken(); var s = new Session { UserId = u.Id, RefreshHash = tokens.Hash(raw), ExpiresAt = clock.GetUtcNow().UtcDateTime.AddDays(14) }; db.Sessions.Add(s); return new(tokens.AccessToken(u, s), raw, s.ExpiresAt); }
    public async Task<TokenPair> RefreshAsync(string raw, CancellationToken ct)
    { await using var tx = await db.BeginTransactionAsync(ct); var hash = tokens.Hash(raw); var s = await db.Sessions.SingleOrDefaultAsync(x => x.RefreshHash == hash, ct); Guard.Against(s is null || s.RevokedAt != null || s.ExpiresAt <= clock.GetUtcNow().UtcDateTime, "INVALID_SESSION", "Phiên không hợp lệ.", 401); var u = Guard.Found(await db.Users.FindAsync([s!.UserId], ct)); Guard.Against(!u.Active || !u.Verified, "INVALID_SESSION", "Phiên không hợp lệ.", 401); s.RevokedAt = clock.GetUtcNow().UtcDateTime; var pair = Issue(u); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return pair; }
    async Task RevokeAll(Guid id, CancellationToken ct) { foreach (var s in await db.Sessions.Where(x => x.UserId == id && x.RevokedAt == null).ToListAsync(ct)) s.RevokedAt = clock.GetUtcNow().UtcDateTime; }
    public async Task LogoutAsync(bool all, CancellationToken ct) { if (all) await RevokeAll(actor.UserId, ct); else { var s = await db.Sessions.FindAsync([actor.SessionId], ct); if (s != null) s.RevokedAt = clock.GetUtcNow().UtcDateTime; } await db.SaveChangesAsync(ct); }
    public async Task ChangePasswordAsync(string current, string password, CancellationToken ct) { Password(password); var u = Guard.Found(await db.Users.FindAsync([actor.UserId], ct)); Guard.Against(!passwords.Verify(u, current), "INVALID_CREDENTIALS", "Mật khẩu hiện tại không đúng.", 401); u.PasswordHash = passwords.Hash(u, password); await RevokeAll(u.Id, ct); ops.Audit("PasswordChanged", u); await db.SaveChangesAsync(ct); }
    public async Task<UserView> MeAsync(CancellationToken ct) => View(Guard.Found(await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == actor.UserId, ct)));
    public async Task<UserView> UpdateAsync(string name, string phone, DateOnly? dob, Guid version, CancellationToken ct)
    { var u = Guard.Found(await db.Users.FindAsync([actor.UserId], ct)); Guard.Version(u, version); Guard.Against(dob > DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), "INVALID_BIRTH_DATE", "Ngày sinh không hợp lệ."); u.Name = Guard.Text(name, "Họ tên", 100); Guard.Against(phone != u.Phone, "CONTACT_VERIFICATION_REQUIRED", "Đổi số liên hệ cần quy trình xác minh; không cho sửa trực tiếp."); u.DateOfBirth = dob; ops.Audit("ProfileUpdated", u); await db.SaveChangesAsync(ct); return View(u); }
}
