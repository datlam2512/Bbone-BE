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
        modelBuilder.Entity<DirectoryProduct>().HasKey(product => product.Slug);
        modelBuilder.Entity<DirectoryClinic>().HasKey(clinic => clinic.Slug);
        modelBuilder.Entity<DirectoryProductSize>().HasKey(size => new { size.ProductSlug, size.Size });
        modelBuilder.Entity<DirectoryProduct>().HasMany(product => product.Sizes)
            .WithOne().HasForeignKey(size => size.ProductSlug);
    }
}

