using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api.Hosting;

public static class DatabaseInitialization
{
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
