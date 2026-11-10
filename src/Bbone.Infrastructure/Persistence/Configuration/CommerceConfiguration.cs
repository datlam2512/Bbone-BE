using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureCommerce(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Order>().HasIndex(x => new
            {
                x.UserId,
                x.CreatedAt
            });
        modelBuilder.Entity<Order>().ToTable(t => t.HasCheckConstraint(
            "ck_order_amount",
            "\"Subtotal\" >= 0 AND \"Discount\" >= 0 AND \"ShippingFee\" >= 0 AND \"Total\" = \"Subtotal\" - \"Discount\" + \"ShippingFee\" AND \"Total\" >= 0"
        ));
        modelBuilder.Entity<OrderLine>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<OrderLine>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Payment>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Payment>().HasIndex(x => x.BankEvidenceReference).IsUnique().HasFilter("\"BankEvidenceReference\" <> ''");
        modelBuilder.Entity<Payment>().HasIndex(x => x.ProviderReference).IsUnique().HasFilter("\"ProviderReference\" <> ''");
        modelBuilder.Entity<Refund>().HasOne<Payment>().WithMany().HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Refund>().ToTable(t => t.HasCheckConstraint("ck_refund_positive", "\"Amount\" > 0"));
        modelBuilder.Entity<Order>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
