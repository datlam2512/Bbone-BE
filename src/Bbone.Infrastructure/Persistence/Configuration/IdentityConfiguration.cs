using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureIdentity(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRole>().HasKey(x => x.Id);
        modelBuilder.Entity<UserRole>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<UserRole>().HasIndex(x => new
            {
                x.UserId,
                x.Role
            }).IsUnique();
        modelBuilder.Entity<UserRole>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<User>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<Session>().HasIndex(x => x.RefreshHash).IsUnique();
        modelBuilder.Entity<IdentityToken>().HasIndex(x => x.TokenHash).IsUnique();
        modelBuilder.Entity<ClinicGrant>().HasIndex(x => new
            {
                x.UserId,
                x.ClinicId
            }).IsUnique();
        modelBuilder.Entity<ClinicGrant>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClinicGrant>().HasOne<Clinic>().WithMany().HasForeignKey(x => x.ClinicId).OnDelete(DeleteBehavior.Restrict);
        // All owned personal records reference a real user, without cascading historical deletion.
        modelBuilder.Entity<Session>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<IdentityToken>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Consent>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Address>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DataRequest>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
