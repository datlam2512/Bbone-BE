using Bbone.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bbone.Infrastructure.Persistence.Configuration;

internal static partial class BboneModelConfiguration
{
    private static void ConfigureCare(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SymptomCheckRecord>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SymptomCheckRecord>().Property(x => x.AnswersJson).HasMaxLength(20000);
        modelBuilder.Entity<SymptomCheckRecord>().Property(x => x.Advice).HasMaxLength(10000);
        modelBuilder.Entity<SymptomCheckRecord>().HasIndex(x => new { x.UserId, x.CreatedAt });
        modelBuilder.Entity<Article>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<Article>().Property(x => x.Content).HasMaxLength(100000);
        modelBuilder.Entity<ScreeningDefinition>().HasIndex(x => new
            {
                x.Region,
                x.Revision
            }).IsUnique();
        modelBuilder.Entity<ScreeningDefinition>().HasIndex(x => x.Region).IsUnique().HasFilter("\"Published\" = true");
        modelBuilder.Entity<ScreeningDefinition>().Property(x => x.QuestionsJson).HasMaxLength(100000);
        modelBuilder.Entity<ScreeningDefinition>().Property(x => x.RulesJson).HasMaxLength(100000);
        modelBuilder.Entity<ScreeningDefinition>().Property(x => x.Advice).HasMaxLength(10000);
        modelBuilder.Entity<ScreeningResult>().HasOne<ScreeningDefinition>().WithMany().HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScreeningResult>().Property(x => x.AnswersJson).HasMaxLength(100000);
        modelBuilder.Entity<ScreeningResult>().Property(x => x.AdviceSnapshot).HasMaxLength(20000);
        modelBuilder.Entity<Encounter>().HasIndex(x => x.AppointmentId).IsUnique();
        modelBuilder.Entity<Encounter>().HasOne<Appointment>().WithMany().HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClinicalRecord>().HasOne<Encounter>().WithMany().HasForeignKey(x => x.EncounterId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ClinicalRecord>().Property(x => x.Notes).HasMaxLength(30000);
        modelBuilder.Entity<ClinicalRecord>().Property(x => x.Diagnosis).HasMaxLength(10000);
        modelBuilder.Entity<ClinicalRecord>().Property(x => x.PrescriptionJson).HasMaxLength(30000);
        modelBuilder.Entity<Review>().HasIndex(x => new
            {
                x.UserId,
                x.Kind,
                x.TargetId,
                x.EligibilityId
            }).IsUnique();
        modelBuilder.Entity<Review>().ToTable(t => t.HasCheckConstraint("ck_review_rating", "\"Rating\" BETWEEN 1 AND 5"));
        modelBuilder.Entity<ScreeningResult>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Review>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
