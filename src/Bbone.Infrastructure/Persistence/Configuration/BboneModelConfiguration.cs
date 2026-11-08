using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        ConfigureConventions(modelBuilder);
        ConfigureIdentity(modelBuilder);
        ConfigureBookings(modelBuilder);
        ConfigureCatalog(modelBuilder);
        ConfigureCommerce(modelBuilder);
        ConfigureDelivery(modelBuilder);
        ConfigureCare(modelBuilder);
        ConfigureOperations(modelBuilder);
        ConfigureExtensions(modelBuilder);
    }
}

