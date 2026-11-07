using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureCatalog(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasIndex(x => x.Sku).IsUnique();
        modelBuilder.Entity<Product>().ToTable(t =>
            {
                t.HasCheckConstraint("ck_product_inventory", "\"OnHand\" >= 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"OnHand\"");
                t.HasCheckConstraint("ck_product_price", "\"Price\" >= 0");
            });
        modelBuilder.Entity<Product>().Property(x => x.Description).HasMaxLength(20000);
        modelBuilder.Entity<CartItem>().HasIndex(x => new
            {
                x.UserId,
                x.ProductId
            }).IsUnique();
        modelBuilder.Entity<CartItem>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CartItem>().ToTable(t => t.HasCheckConstraint("ck_cart_quantity", "\"Quantity\" > 0 AND \"Quantity\" <= 1000"));
        modelBuilder.Entity<Coupon>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Coupon>().ToTable(t => t.HasCheckConstraint("ck_coupon_limit", "\"Used\" >= 0 AND \"Used\" <= \"Limit\" AND \"Discount\" >= 0"));
        modelBuilder.Entity<CartItem>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
