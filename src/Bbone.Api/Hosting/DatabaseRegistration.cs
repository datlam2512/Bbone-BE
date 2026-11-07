using Bbone.Application;
using Bbone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Api.Hosting;

public static class DatabaseRegistration
{
    public static void AddDatabaseServices(this WebApplicationBuilder builder)
    {
        var dbProvider = builder.Configuration["Database:Provider"] ?? "Postgres";
        if (dbProvider == "Sqlite" && !builder.Environment.IsDevelopment()
            && !builder.Environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException("SQLite is for development/tests only.");
        }

        builder.Services.AddDbContext<BboneDbContext>(o =>
            {
                var cs = builder.Configuration.GetConnectionString("Database") ?? throw new InvalidOperationException("ConnectionStrings:Database is required.");
                if (dbProvider == "Sqlite")
                {
                    o.UseSqlite(cs);
                }
                else
                {
                    o.UseNpgsql(cs);
                }
            });
        builder.Services.AddScoped<IBboneDb>(s => s.GetRequiredService<BboneDbContext>());
    }
}
