using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureBookings(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClinicService>().HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Slot>().HasOne<ClinicService>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Slot>().HasOne<User>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Slot>().HasIndex(x => new
            {
                x.DoctorId,
                x.StartsAt,
                x.EndsAt
            });
        modelBuilder.Entity<Slot>().ToTable(t => t.HasCheckConstraint("ck_slot_capacity", "\"Capacity\" > 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"Capacity\""));
        modelBuilder.Entity<BookingHold>().HasOne<Slot>().WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookingHold>().HasIndex(x => new
            {
                x.Released,
                x.Converted,
                x.ExpiresAt
            });
        modelBuilder.Entity<Appointment>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Appointment>().HasOne<Slot>().WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Appointment>().HasIndex(x => new
            {
                x.ClinicId,
                x.StartsAt
            });
        modelBuilder.Entity<Appointment>().HasIndex(x => new
            {
                x.UserId,
                x.StartsAt
            });
        modelBuilder.Entity<AppointmentEvent>().HasOne<Appointment>().WithMany().HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookingHold>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Appointment>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
