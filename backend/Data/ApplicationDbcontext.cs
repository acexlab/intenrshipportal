using Microsoft.EntityFrameworkCore;
using backend.Models;

namespace backend.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options
        ) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }

        public DbSet<Internship> Internships { get; set; }

        public DbSet<Application> Applications { get; set; }

        public DbSet<InternshipMaterial> InternshipMaterials { get; set; }

        public DbSet<InternshipQuestion> InternshipQuestions { get; set; }

        public DbSet<InternshipAssessmentResult> InternshipAssessmentResults { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<Feedback> Feedbacks { get; set; }

        public DbSet<Certificate> Certificates { get; set; }

        public DbSet<PendingUserRegistration> PendingUserRegistrations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(x => x.Email)
                .IsUnique();

            modelBuilder.Entity<Internship>()
                .HasOne(x => x.Creator)
                .WithMany()
                .HasForeignKey(x => x.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Application>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Application>()
                .HasOne(x => x.Internship)
                .WithMany()
                .HasForeignKey(x => x.InternshipId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InternshipQuestion>()
                .HasOne(x => x.Internship)
                .WithMany(x => x.Questions)
                .HasForeignKey(x => x.InternshipId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InternshipAssessmentResult>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InternshipAssessmentResult>()
                .HasOne(x => x.Internship)
                .WithMany()
                .HasForeignKey(x => x.InternshipId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Notification>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Feedback>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Feedback>()
                .HasOne(x => x.Internship)
                .WithMany()
                .HasForeignKey(x => x.InternshipId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Certificate>()
                .HasIndex(x => x.VerificationCode)
                .IsUnique();

            modelBuilder.Entity<Certificate>()
                .HasIndex(x => x.ApplicationId)
                .IsUnique();

            modelBuilder.Entity<Certificate>()
                .HasOne(x => x.Application)
                .WithMany()
                .HasForeignKey(x => x.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Certificate>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Certificate>()
                .HasOne(x => x.Internship)
                .WithMany()
                .HasForeignKey(x => x.InternshipId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PendingUserRegistration>()
                .HasIndex(x => x.Email)
                .IsUnique();
        }
    }
}
