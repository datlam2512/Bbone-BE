using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api.Hosting;

public static class DatabaseInitialization
{
    /// <summary>One-shot production command for a new deployment; never runs as part of normal API startup.</summary>
    public static async Task<bool> CreateProductionAdminIfRequestedAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Bootstrap:CreateProductionAdmin"))
        {
            return false;
        }

        if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException("Production admin bootstrap is only for a one-shot non-development deployment job.");
        }

        var email = app.Configuration["Bootstrap:Email"]?.Trim().ToLowerInvariant();
        var password = app.Configuration["Bootstrap:Password"];
        var totpSecret = app.Configuration["Bootstrap:TotpSecret"]?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(email) || !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new InvalidOperationException("Bootstrap:Email must be a valid email address.");
        if (string.IsNullOrEmpty(password) || password.Length < 16 || password.Length > 128)
            throw new InvalidOperationException("Bootstrap:Password must contain 16 to 128 characters.");
        if (string.IsNullOrEmpty(totpSecret) || totpSecret.Length != 32 || totpSecret.Any(c => !"ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".Contains(c)))
            throw new InvalidOperationException("Bootstrap:TotpSecret must be a 32-character Base32 TOTP secret.");

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        if (await db.Users.AnyAsync(user => user.Role == Roles.Admin))
            throw new InvalidOperationException("An admin account already exists; production bootstrap is one-time and will not modify accounts.");
        if (await db.Users.AnyAsync(user => user.Email == email))
            throw new InvalidOperationException("Bootstrap email already belongs to an account; choose an unused email.");

        var user = new User
        {
            Email = email,
            Name = "BBONE Administrator",
            Role = Roles.Admin,
            Verified = true,
            MfaEnabled = true,
            MfaSecret = scope.ServiceProvider.GetRequiredService<ISecretCipher>().Protect(totpSecret)
        };
        user.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordService>().Hash(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return true;
    }

    public static async Task<bool> ApplyRequestedMigrationsAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Migrate"))
        {
            return false;
        }

        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<BboneDbContext>().Database.MigrateAsync();
        return true;
    }

    /// <summary>Bootstrap/demo chỉ dành Development; production dùng migration job và tài khoản được cấp riêng.</summary>

    public static async Task InitializeDevelopmentDataAsync(this WebApplication app)
    {
        var dbProvider = app.Configuration["Database:Provider"] ?? "Postgres";
        if (app.Environment.IsDevelopment())
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
            if (dbProvider == "Sqlite")
            {
                await db.Database.EnsureCreatedAsync();
            }

            var email = app.Configuration["Bootstrap:Email"];
            var password = app.Configuration["Bootstrap:Password"];
            if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(password) && !await db.Users.AnyAsync())
            {
                if (password.Length < 16)
                {
                    throw new InvalidOperationException("Bootstrap password must have at least 16 characters.");
                }

                var user = new User
                {
                    Email = email.Trim().ToLowerInvariant(),
                    Name = "BBONE Administrator",
                    Role = Roles.Admin,
                    Verified = true
                };
                user.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordService>().Hash(user, password);
                var mfa = app.Configuration["Bootstrap:TotpSecret"];
                if (!string.IsNullOrWhiteSpace(mfa))
                {
                    user.MfaSecret = scope.ServiceProvider.GetRequiredService<ISecretCipher>().Protect(mfa);
                    user.MfaEnabled = true;
                }

                db.Users.Add(user);
                await db.SaveChangesAsync();
            }
        }

        if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Bootstrap:SeedDemoData"))
        {
            var password = app.Configuration["Bootstrap:Password"] ?? throw new InvalidOperationException("Explicit Bootstrap:Password required for demo seeding.");
            using var scope = app.Services.CreateScope();
            await DevelopmentSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<BboneDbContext>(), scope.ServiceProvider.GetRequiredService<IPasswordService>(), password);
        }
    }
}
