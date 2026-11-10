using System.Net.Http.Headers;
using Bbone.Application;
using Bbone.Domain;
using Bbone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bbone.Tests;

public sealed class ApiFixture(bool simulation = false, bool screening = false, bool recordCommands = false, bool extendedIntegrations = false, bool manualPayments = false) : WebApplicationFactory<Program>
{
    public QueryCounter Counter { get; } = new();

    readonly string directory = Path.Combine(Path.GetTempPath(), "bbone-test-" + Guid.NewGuid().ToString("N"));
    readonly string? postgres = Environment.GetEnvironmentVariable("BBONE_TEST_POSTGRES");
    readonly string databaseName = "bbone_test_" + Guid.NewGuid().ToString("N");
    public const string WebhookSecret = "tests-only-hook-secret-at-least-32-bytes-long-xxxxxx";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(directory);
        if (recordCommands)
        {
            builder.ConfigureServices(services => services.AddDbContext<BboneDbContext>(options => options.AddInterceptors(Counter)));
        }

        if (extendedIntegrations)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IExternalIdentityVerifier>();
                services.AddSingleton<IExternalIdentityVerifier, TestExternalIdentityVerifier>();
                services.RemoveAll<IPrescriptionSigner>();
                services.AddSingleton<IPrescriptionSigner, TestPrescriptionSigner>();
                services.RemoveAll<IFileScanner>();
                services.AddSingleton<IFileScanner, TestFileScanner>();
                services.Configure<Bbone.Infrastructure.Integrations.FileStorageOptions>(o => o.Root = Path.Combine(directory, "private-files"));
            });
        }
        builder.UseEnvironment("Testing");
        var cs = postgres == null ? "Data Source=" + Path.Combine(directory, "test.db") + ";Foreign Keys=True;Default Timeout=10" : new Npgsql.NpgsqlConnectionStringBuilder(postgres)
        {
            Database = databaseName
        }.ConnectionString;
        var settings = new Dictionary<string, string?>
        {
            ["Delivery:Mode"] = "Simulation",
            ["Business:PrescriptionsEnabled"] = extendedIntegrations ? "true" : "false",
            ["Business:ScreeningEnabled"] = screening ? "true" : "false",
            ["Payments:Mode"] = manualPayments ? "VietQrManual" : simulation ? "VietQrSimulation" : "Disabled",
            ["VietQrManual:BankCode"] = "VCB",
            ["VietQrManual:AccountNumber"] = "TEST12345",
            ["VietQrManual:AccountName"] = "BBONE TEST ONLY",
            ["Database:Provider"] = postgres == null ? "Sqlite" : "Postgres",
            ["ConnectionStrings:Database"] = cs,
            ["Jwt:SigningKey"] = "tests-only-signing-key-with-more-than-forty-eight-bytes-xxxxxxxxxxxxxxxxxxxxxxxxxxxx",
            ["Business:RequireMfaForPrivilegedUsers"] = "false",
            ["PublicMedia:Root"] = Path.Combine(directory, "public-media"),
            ["DataProtection:KeyPath"] = Path.Combine(directory, "keys"),
            ["Webhooks:Carrier:Secret"] = WebhookSecret,
            ["Webhooks:Payments:Secret"] = WebhookSecret
        };
        foreach (var setting in settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }
    }

    public async Task InitializeAsync()
    {
        if (postgres != null)
        {
            await using var connection = new Npgsql.NpgsqlConnection(postgres);
            await connection.OpenAsync();
            await using var command = new Npgsql.NpgsqlCommand("CREATE DATABASE \"" + databaseName + "\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        if (postgres == null)
        {
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            await db.Database.MigrateAsync();
        }
    }

    public async Task<User> UserAsync(string role = Roles.Customer, bool verified = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var u = new User
        {
            Email = Guid.NewGuid().ToString("N") + "@example.test",
            Name = "Test User",
            Role = role,
            Verified = verified,
            Phone = "0900000000"
        };
        u.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordService>().Hash(u, "Test-password-123456!");
        db.Users.Add(u);
        await db.SaveChangesAsync();
        return u;
    }

    public async Task<HttpClient> ClientAsync(User u)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var t = scope.ServiceProvider.GetRequiredService<ITokenIssuer>();
        var session = new Session
        {
            UserId = u.Id,
            RefreshHash = t.Hash(t.RandomToken()),
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", t.AccessToken(u, session));
        return client;
    }

    public async Task<Product> ProductAsync(int stock = 10)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var p = new Product
        {
            Sku = Guid.NewGuid().ToString("N"),
            Name = "BBONE Test Product",
            Category = "Supplements",
            Brand = "BBONE",
            Description = "Test content",
            Price = 100000,
            OnHand = stock,
            Published = true
        };
        db.Products.Add(p);
        await db.SaveChangesAsync();
        return p;
    }

    public async Task<Slot> SlotAsync(int capacity = 1)
    {
        var doctor = await UserAsync(Roles.Doctor);
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var c = new Clinic
        {
            Name = "Test Clinic",
            Address = "Test Address",
            Phone = "0900000000"
        };
        db.Clinics.Add(c);
        var svc = new ClinicService
        {
            ClinicId = c.Id,
            Name = "Consultation",
            Price = 300000
        };
        db.ClinicServices.Add(svc);
        db.ClinicGrants.Add(new ClinicGrant
            {
                ClinicId = c.Id,
                UserId = doctor.Id
            });
        var slot = new Slot
        {
            ClinicId = c.Id,
            ServiceId = svc.Id,
            DoctorId = doctor.Id,
            StartsAt = DateTime.UtcNow.AddDays(7),
            EndsAt = DateTime.UtcNow.AddDays(7).AddMinutes(30),
            Capacity = capacity
        };
        db.Slots.Add(slot);
        await db.SaveChangesAsync();
        return slot;
    }

    public async Task<T> GetAsync<T>(Guid id)
    where T : Entity
    {
        using var scope = Services.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<BboneDbContext>().Set<T>().AsNoTracking().SingleAsync(x => x.Id == id));
    }

    public async Task SetAsync<T>(Guid id, Action<T> change)
    where T : Entity
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BboneDbContext>();
        var x = await db.Set<T>().SingleAsync(x => x.Id == id);
        change(x);
        await db.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && postgres != null)
        {
            Npgsql.NpgsqlConnection.ClearAllPools();
            using var connection = new Npgsql.NpgsqlConnection(postgres);
            connection.Open();
            using var command = new Npgsql.NpgsqlCommand("DROP DATABASE IF EXISTS \"" + databaseName + "\" WITH (FORCE)", connection);
            command.ExecuteNonQuery();
        }
    }
}

