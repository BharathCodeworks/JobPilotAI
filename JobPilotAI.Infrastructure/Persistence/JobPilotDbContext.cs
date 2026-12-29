using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JobPilotAI.Infrastructure.Persistence;

public class JobPilotDbContext : IdentityDbContext<ApplicationUser>
{
    public JobPilotDbContext(DbContextOptions<JobPilotDbContext> options)
        : base(options)
    {
    }

    public DbSet<CandidateProfile> CandidateProfiles => Set<CandidateProfile>();

    public DbSet<Skill> Skills => Set<Skill>();

    public DbSet<CandidateSkill> CandidateSkills => Set<CandidateSkill>();

    public DbSet<Job> Jobs => Set<Job>();

    public DbSet<Company> Companies => Set<Company>();

    public DbSet<JobMatch> JobMatches => Set<JobMatch>();

    public DbSet<JobApplication> JobApplications => Set<JobApplication>();

    public DbSet<Resume> Resumes => Set<Resume>();

    public DbSet<InterviewQuestion> InterviewQuestions => Set<InterviewQuestion>();

    public DbSet<InterviewPractice> InterviewPractices => Set<InterviewPractice>();

    public DbSet<JobAlert> JobAlerts => Set<JobAlert>();

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<StoredRefreshToken> RefreshTokens => Set<StoredRefreshToken>();

    public override int SaveChanges()
    {
        ApplyUtcTimestamps();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyUtcTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyUtcTimestamps()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = null;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(entity => entity.CreatedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<StoredRefreshToken>(entity =>
        {
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasIndex(token => new { token.UserId, token.ExpiresAtUtc });
            entity.Property(token => token.RowVersion).IsRowVersion();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CandidateProfile>()
            .HasIndex(c => c.Email)
            .IsUnique();

        modelBuilder.Entity<CandidateProfile>()
            .Property(c => c.ExpectedSalary)
            .HasPrecision(18, 2);
        modelBuilder.Entity<CandidateProfile>()
            .Property(c => c.UserId)
            .HasMaxLength(450);
        modelBuilder.Entity<CandidateProfile>()
            .HasIndex(c => c.UserId)
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");
        modelBuilder.Entity<CandidateProfile>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Candidate - Skills
        modelBuilder.Entity<CandidateSkill>()
            .HasOne(cs => cs.CandidateProfile)
            .WithMany()
            .HasForeignKey(cs => cs.CandidateProfileId);

        modelBuilder.Entity<CandidateSkill>()
            .HasOne(cs => cs.Skill)
            .WithMany()
            .HasForeignKey(cs => cs.SkillId);

        // Candidate - Job Matches
        modelBuilder.Entity<JobMatch>()
            .HasOne(jm => jm.CandidateProfile)
            .WithMany()
            .HasForeignKey(jm => jm.CandidateProfileId);

        modelBuilder.Entity<JobMatch>()
            .HasOne(jm => jm.Job)
            .WithMany()
            .HasForeignKey(jm => jm.JobId);

        // Candidate - Job Applications
        modelBuilder.Entity<JobApplication>()
            .HasOne(ja => ja.CandidateProfile)
            .WithMany()
            .HasForeignKey(ja => ja.CandidateProfileId);

        modelBuilder.Entity<JobApplication>()
            .HasOne(ja => ja.Job)
            .WithMany()
            .HasForeignKey(ja => ja.JobId);

        // Company - Jobs
        modelBuilder.Entity<Job>()
            .HasOne(j => j.Company)
            .WithMany()
            .HasForeignKey(j => j.CompanyId)
            .OnDelete(DeleteBehavior.SetNull);

        // Candidate - Resume
        modelBuilder.Entity<Resume>()
            .HasOne(r => r.CandidateProfile)
            .WithMany()
            .HasForeignKey(r => r.CandidateProfileId);

        // Candidate - Interview Practice
        modelBuilder.Entity<InterviewPractice>()
            .HasOne(ip => ip.CandidateProfile)
            .WithMany()
            .HasForeignKey(ip => ip.CandidateProfileId);

        // Candidate - Job Alert
        modelBuilder.Entity<JobAlert>()
            .HasOne(ja => ja.CandidateProfile)
            .WithMany()
            .HasForeignKey(ja => ja.CandidateProfileId);

        // Candidate - Notification
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.CandidateProfile)
            .WithMany()
            .HasForeignKey(n => n.CandidateProfileId);
    }
}
