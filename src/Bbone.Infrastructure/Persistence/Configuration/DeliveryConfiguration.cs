using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureDelivery(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Shipment>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Shipment>().HasIndex(x => x.OrderId).IsUnique().HasFilter("\"Terminal\" = false");
        modelBuilder.Entity<Shipment>().HasIndex(x => new
            {
                x.Carrier,
                x.TrackingCode
            }).IsUnique();
        modelBuilder.Entity<Shipment>().HasIndex(x => new
            {
                x.Status,
                x.Eta
            });
        modelBuilder.Entity<ShipmentEvent>().HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ShipmentEvent>().HasIndex(x => new
            {
                x.Source,
                x.ExternalEventId
            }).IsUnique();
    }
}
