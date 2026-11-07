using Bbone.Application;
using Bbone.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;

namespace Bbone.Api.Hosting;

public static class DataProtectionRegistration
{
    public static void AddDataProtectionServices(this WebApplicationBuilder builder)
    {
        var keyPath = builder.Configuration["DataProtection:KeyPath"];
        if (string.IsNullOrWhiteSpace(keyPath) && !builder.Environment.IsDevelopment()
            && !builder.Environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException("Configure persistent protected DataProtection:KeyPath before production.");
        }

        keyPath ??= Path.Combine(builder.Environment.ContentRootPath, ".data", "keys");
        Directory.CreateDirectory(keyPath);
        builder.Services.AddDataProtection().SetApplicationName("BBONE").PersistKeysToFileSystem(new DirectoryInfo(keyPath));
        builder.Services.AddSingleton<ISecretCipher, SecretCipher>();
        builder.Services.AddSingleton<ITotp, Totp>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.Configure<BusinessOptions>(builder.Configuration.GetSection("Business"));
    }
}
