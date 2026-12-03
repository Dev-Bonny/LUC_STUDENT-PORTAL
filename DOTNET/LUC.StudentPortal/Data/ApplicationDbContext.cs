using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LUC.StudentPortal.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<RegistrationSubmission> RegistrationSubmissions => Set<RegistrationSubmission>();

        public DbSet<IntegrationAttempt> IntegrationAttempts => Set<IntegrationAttempt>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<RegistrationSubmission>(entity =>
        {
            // One submission per account; the retry worker will query by status.
            entity.HasIndex(s => s.UserId).IsUnique();
            entity.HasIndex(s => s.Status);

            entity.HasOne(s => s.User)
                  .WithMany()
                  .HasForeignKey(s => s.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Lengths mirror the Business Central field lengths.
            entity.Property(s => s.FirstName).HasMaxLength(50);
            entity.Property(s => s.MiddleName).HasMaxLength(50);
            entity.Property(s => s.LastName).HasMaxLength(50);
            entity.Property(s => s.NationalityCode).HasMaxLength(10);
            entity.Property(s => s.IdNumber).HasMaxLength(30);
            entity.Property(s => s.Email).HasMaxLength(80);
            entity.Property(s => s.PhoneNumber).HasMaxLength(30);
            entity.Property(s => s.PostalAddress).HasMaxLength(100);
            entity.Property(s => s.ProgrammeCode).HasMaxLength(20);
            entity.Property(s => s.AcademicYear).HasMaxLength(9);
            entity.Property(s => s.AdmissionReference).HasMaxLength(30);
            entity.Property(s => s.StudentNumber).HasMaxLength(20);
            entity.Property(s => s.LastError).HasMaxLength(500);

            // Store enums as readable text.
            entity.Property(s => s.Gender).HasConversion<string>().HasMaxLength(20);
            entity.Property(s => s.IdDocumentType).HasConversion<string>().HasMaxLength(20);
            entity.Property(s => s.Intake).HasConversion<string>().HasMaxLength(20);
            entity.Property(s => s.StudyMode).HasConversion<string>().HasMaxLength(20);
            entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        });

        builder.Entity<IntegrationAttempt>(entity =>
            {
                entity.HasIndex(a => a.SubmissionId);

                // Attempt logs belong to their submission and go with it.
                entity.HasOne(a => a.Submission)
                    .WithMany()
                    .HasForeignKey(a => a.SubmissionId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Property(a => a.Operation).HasMaxLength(20);
                entity.Property(a => a.Outcome).HasMaxLength(20);
                entity.Property(a => a.ErrorSummary).HasMaxLength(500);
            });
    }
}