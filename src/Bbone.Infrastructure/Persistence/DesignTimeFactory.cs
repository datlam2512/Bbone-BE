using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bbone.Infrastructure.Persistence;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<BboneDbContext>
{
    public BboneDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Database") ?? "Host=localhost;Database=bbone;Username=bbone";
        return new BboneDbContext(new DbContextOptionsBuilder<BboneDbContext>().UseNpgsql(cs).Options);
    }
}
