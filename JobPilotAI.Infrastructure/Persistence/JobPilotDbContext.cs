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
    public DbSet<JobSkill> JobSkills => Set<JobSkill>();
    public DbSet<ApplicationStatusHistory> ApplicationStatusHistory => Set<ApplicationStatusHistory>();
    public DbSet<InterviewSession> InterviewSessions => Set<InterviewSession>();
    public DbSet<InterviewAnswer> InterviewAnswers => Set<InterviewAnswer>();
    public DbSet<JobIngestionRun> JobIngestionRuns => Set<JobIngestionRun>();
    public DbSet<ConnectedAccount> ConnectedAccounts => Set<ConnectedAccount>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<UnifiedMessage> UnifiedMessages => Set<UnifiedMessage>();
    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
    public DbSet<MessageSyncCheckpoint> MessageSyncCheckpoints => Set<MessageSyncCheckpoint>();
    public DbSet<MessageWebhookEvent> MessageWebhookEvents => Set<MessageWebhookEvent>();
    public DbSet<MessageDeliveryStatus> MessageDeliveryStatuses => Set<MessageDeliveryStatus>();
    public DbSet<RecruiterContact> RecruiterContacts => Set<RecruiterContact>();
    public DbSet<MessageFollowUp> MessageFollowUps => Set<MessageFollowUp>();
    public DbSet<MessageAIAnalysis> MessageAIAnalyses => Set<MessageAIAnalysis>();
    public DbSet<GmailOAuthState> GmailOAuthStates => Set<GmailOAuthState>();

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
            entity.HasIndex(token => token.TokenFamilyId);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CandidateProfile>()
            .HasIndex(c => c.Email)
            .IsUnique();

        modelBuilder.Entity<CandidateProfile>().HasQueryFilter(candidate => !candidate.IsDeleted);
        modelBuilder.Entity<CandidateProfile>().ToTable(table => table.HasCheckConstraint("CK_CandidateProfiles_Experience", "TotalExperienceYears BETWEEN 0 AND 50"));
        modelBuilder.Entity<CandidateProfile>().ToTable(table => table.HasCheckConstraint("CK_CandidateProfiles_ExpectedSalary", "ExpectedSalary >= 0 AND ExpectedSalary <= 100000000"));
        modelBuilder.Entity<CandidateProfile>().ToTable(table => table.HasCheckConstraint("CK_CandidateProfiles_NoticePeriod", "NoticePeriodDays IS NULL OR NoticePeriodDays BETWEEN 0 AND 365"));
        modelBuilder.Entity<CandidateProfile>().Property(candidate => candidate.DeletedAtUtc).HasColumnType("datetime2");

        modelBuilder.Entity<CandidateProfile>()
            .Property(c => c.ExpectedSalary)
            .HasPrecision(18, 2);
        modelBuilder.Entity<CandidateProfile>()
            .Property(c => c.UserId)
            .HasMaxLength(450);
        modelBuilder.Entity<CandidateProfile>()
            .HasIndex(c => c.UserId)
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL AND [IsDeleted] = 0");
        modelBuilder.Entity<CandidateProfile>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CandidateProfile>().Property(candidate => candidate.PreferredLocations).HasMaxLength(1000);
        modelBuilder.Entity<CandidateProfile>().Property(candidate => candidate.CurrentCompany).HasMaxLength(200);
        modelBuilder.Entity<CandidateProfile>().Property(candidate => candidate.EmploymentPreferences).HasMaxLength(1000);
        modelBuilder.Entity<CandidateProfile>().Property(candidate => candidate.LinkedInUrl).HasMaxLength(2048);
        modelBuilder.Entity<CandidateProfile>().Property(candidate => candidate.GitHubUrl).HasMaxLength(2048);
        modelBuilder.Entity<CandidateProfile>().Property(candidate => candidate.PortfolioUrl).HasMaxLength(2048);

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.Property(skill => skill.Name).HasMaxLength(200).IsRequired();
            entity.Property(skill => skill.NormalizedName).HasMaxLength(200).IsRequired();
            entity.HasIndex(skill => skill.NormalizedName).IsUnique();
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.Property(company => company.Name).HasMaxLength(300).IsRequired();
            entity.Property(company => company.NormalizedName).HasMaxLength(300).IsRequired();
            entity.HasIndex(company => company.NormalizedName).IsUnique();
        });

        modelBuilder.Entity<CandidateSkill>(entity =>
        {
            entity.HasQueryFilter(link => !link.CandidateProfile.IsDeleted);
            entity.HasIndex(link => new { link.CandidateProfileId, link.SkillId }).IsUnique();
            entity.HasIndex(link => new { link.SkillId, link.CandidateProfileId });
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_CandidateSkills_Experience", "ExperienceInMonths >= 0");
                table.HasCheckConstraint("CK_CandidateSkills_Proficiency", "ProficiencyLevel BETWEEN 1 AND 4");
            });
        });

        modelBuilder.Entity<JobSkill>(entity =>
        {
            entity.HasIndex(link => new { link.JobId, link.SkillId }).IsUnique();
            entity.HasOne(link => link.Job).WithMany(job => job.Skills).HasForeignKey(link => link.JobId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(link => link.Skill).WithMany(skill => skill.Jobs).HasForeignKey(link => link.SkillId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Job>(entity =>
        {
            entity.Property(job => job.JobTitle).HasMaxLength(200).IsRequired();
            entity.Property(job => job.CompanyName).HasMaxLength(300).IsRequired();
            entity.Property(job => job.Location).HasMaxLength(300).IsRequired();
            entity.Property(job => job.Source).HasMaxLength(100).IsRequired();
            entity.Property(job => job.SourceJobId).HasMaxLength(250);
            entity.Property(job => job.NormalizedSourceUrl).HasMaxLength(2048);
            entity.Property(job => job.EmploymentType).HasMaxLength(50).IsRequired();
            entity.Property(job => job.MinSalary).HasPrecision(18, 2);
            entity.Property(job => job.MaxSalary).HasPrecision(18, 2);
            entity.HasIndex(job => new { job.Source, job.SourceJobId }).IsUnique().HasFilter("[SourceJobId] IS NOT NULL");
            entity.HasIndex(job => job.NormalizedSourceUrl).IsUnique().HasFilter("[NormalizedSourceUrl] IS NOT NULL");
            entity.HasIndex(job => new { job.Status, job.IsActive, job.PostedAtUtc });
            entity.ToTable(table => table.HasCheckConstraint("CK_Jobs_SalaryRange", "(MinSalary IS NULL OR MinSalary >= 0) AND (MaxSalary IS NULL OR MaxSalary >= 0) AND (MinSalary IS NULL OR MaxSalary IS NULL OR MinSalary <= MaxSalary)"));
            entity.ToTable(table => table.HasCheckConstraint("CK_Jobs_Experience", "ExperienceRequired IS NULL OR ExperienceRequired >= 0"));
            entity.ToTable(table => table.HasCheckConstraint("CK_Jobs_WorkMode", "WorkMode BETWEEN 1 AND 3"));
            entity.ToTable(table => table.HasCheckConstraint("CK_Jobs_Status", "Status BETWEEN 1 AND 4"));
        });

        // Candidate - Skills
        modelBuilder.Entity<CandidateSkill>()
            .HasOne(cs => cs.CandidateProfile)
            .WithMany(candidate => candidate.Skills)
            .HasForeignKey(cs => cs.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CandidateSkill>()
            .HasOne(cs => cs.Skill)
            .WithMany(skill => skill.Candidates)
            .HasForeignKey(cs => cs.SkillId)
            .OnDelete(DeleteBehavior.Restrict);

        // Candidate - Job Matches
        modelBuilder.Entity<JobMatch>()
            .HasOne(jm => jm.CandidateProfile)
            .WithMany()
            .HasForeignKey(jm => jm.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<JobMatch>()
            .HasOne(jm => jm.Job)
            .WithMany()
            .HasForeignKey(jm => jm.JobId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<JobMatch>().Property(match => match.MatchScore).HasPrecision(5, 2);
        modelBuilder.Entity<JobMatch>().HasQueryFilter(match => !match.CandidateProfile.IsDeleted);
        modelBuilder.Entity<JobMatch>().HasIndex(match => new { match.CandidateProfileId, match.JobId }).IsUnique();
        modelBuilder.Entity<JobMatch>().ToTable(table => table.HasCheckConstraint("CK_JobMatches_Score", "MatchScore BETWEEN 0 AND 100"));

        // Candidate - Job Applications
        modelBuilder.Entity<JobApplication>()
            .HasOne(ja => ja.CandidateProfile)
            .WithMany()
            .HasForeignKey(ja => ja.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<JobApplication>()
            .HasOne(ja => ja.Job)
            .WithMany()
            .HasForeignKey(ja => ja.JobId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<JobApplication>().HasIndex(application => new { application.CandidateProfileId, application.JobId }).IsUnique();
        modelBuilder.Entity<JobApplication>().HasQueryFilter(application => !application.CandidateProfile.IsDeleted);
        modelBuilder.Entity<JobApplication>().HasIndex(application => new { application.CandidateProfileId, application.ApplicationStatus });
        modelBuilder.Entity<JobApplication>().ToTable(table => table.HasCheckConstraint("CK_JobApplications_Status", "ApplicationStatus BETWEEN 1 AND 10"));
        modelBuilder.Entity<JobApplication>().ToTable(table => table.HasCheckConstraint("CK_JobApplications_Method", "ApplicationMethod BETWEEN 1 AND 3"));
        modelBuilder.Entity<JobApplication>().HasOne(application => application.Resume).WithMany().HasForeignKey(application => application.ResumeId).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ApplicationStatusHistory>(entity =>
        {
            entity.HasQueryFilter(history => !history.JobApplication.CandidateProfile.IsDeleted);
            entity.Property(history => history.Note).HasMaxLength(2000);
            entity.HasIndex(history => new { history.JobApplicationId, history.ChangedAtUtc });
            entity.HasOne(history => history.JobApplication).WithMany(application => application.StatusHistory).HasForeignKey(history => history.JobApplicationId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_ApplicationStatusHistory_Status", "Status BETWEEN 1 AND 10"));
        });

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
            .HasForeignKey(r => r.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Resume>().HasIndex(resume => new { resume.CandidateProfileId, resume.IsDefault }).HasFilter("[IsDefault] = 1").IsUnique();
        modelBuilder.Entity<Resume>().Property(resume => resume.ContentHashSha256).HasMaxLength(64);
        modelBuilder.Entity<Resume>().HasQueryFilter(resume => !resume.IsDeleted);

        // Candidate - Interview Practice
        modelBuilder.Entity<InterviewPractice>()
            .HasOne(ip => ip.CandidateProfile)
            .WithMany()
            .HasForeignKey(ip => ip.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<InterviewPractice>().Property(practice => practice.Score).HasPrecision(5, 2);
        modelBuilder.Entity<InterviewPractice>().HasQueryFilter(practice => !practice.CandidateProfile.IsDeleted);
        modelBuilder.Entity<InterviewPractice>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_InterviewPractices_Score", "Score BETWEEN 0 AND 100");
            table.HasCheckConstraint("CK_InterviewPractices_Answers", "TotalQuestions >= 0 AND CorrectAnswers >= 0 AND CorrectAnswers <= TotalQuestions");
        });

        modelBuilder.Entity<InterviewSession>(entity =>
        {
            entity.HasQueryFilter(session => !session.CandidateProfile.IsDeleted);
            entity.HasIndex(session => new { session.CandidateProfileId, session.StartedAtUtc });
            entity.HasOne(session => session.CandidateProfile).WithMany().HasForeignKey(session => session.CandidateProfileId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(session => session.Job).WithMany().HasForeignKey(session => session.JobId).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<InterviewAnswer>(entity =>
        {
            entity.HasQueryFilter(answer => !answer.InterviewSession.CandidateProfile.IsDeleted);
            entity.Property(answer => answer.Score).HasPrecision(5, 2);
            entity.HasIndex(answer => answer.InterviewSessionId);
            entity.HasOne(answer => answer.InterviewSession).WithMany(session => session.Answers).HasForeignKey(answer => answer.InterviewSessionId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_InterviewAnswers_Score", "Score IS NULL OR Score BETWEEN 0 AND 100"));
        });

        // Candidate - Job Alert
        modelBuilder.Entity<JobAlert>()
            .HasOne(ja => ja.CandidateProfile)
            .WithMany()
            .HasForeignKey(ja => ja.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<JobAlert>().Property(alert => alert.MinimumSalary).HasPrecision(18, 2);
        modelBuilder.Entity<JobAlert>().HasQueryFilter(alert => !alert.CandidateProfile.IsDeleted);
        modelBuilder.Entity<JobAlert>().HasIndex(alert => new { alert.CandidateProfileId, alert.IsActive });

        // Candidate - Notification
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.CandidateProfile)
            .WithMany()
            .HasForeignKey(n => n.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Notification>().HasIndex(notification => new { notification.CandidateProfileId, notification.IsRead, notification.CreatedAt });
        modelBuilder.Entity<Notification>().HasQueryFilter(notification => !notification.CandidateProfile.IsDeleted);
        modelBuilder.Entity<JobIngestionRun>().HasIndex(run => new { run.Provider, run.StartedAtUtc });

        modelBuilder.Entity<ConnectedAccount>(entity =>
        {
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ProviderAccountId).HasMaxLength(320).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(320).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Scopes).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.LastErrorSummary).HasMaxLength(1000);
            entity.HasIndex(x => new { x.UserId, x.Provider, x.ProviderAccountId }).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.Provider, x.State });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ProviderConversationId).HasMaxLength(500).IsRequired();
            entity.Property(x => x.ProviderThreadId).HasMaxLength(500);
            entity.Property(x => x.Subject).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.RecruiterName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.RecruiterAddress).HasMaxLength(320).IsRequired();
            entity.HasIndex(x => new { x.UserId, x.LastMessageAtUtc });
            entity.HasIndex(x => new { x.ConnectedAccountId, x.ProviderConversationId }).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ConnectedAccount).WithMany().HasForeignKey(x => x.ConnectedAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.Job).WithMany().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.JobApplication).WithMany().HasForeignKey(x => x.JobApplicationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.RecruiterContact).WithMany().HasForeignKey(x => x.RecruiterContactId).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<UnifiedMessage>(entity =>
        {
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ProviderMessageId).HasMaxLength(500).IsRequired();
            entity.Property(x => x.ProviderThreadId).HasMaxLength(500);
            entity.Property(x => x.InternetMessageId).HasMaxLength(998);
            entity.Property(x => x.SenderName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.SenderAddress).HasMaxLength(320).IsRequired();
            entity.Property(x => x.Recipient).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.BodyText).HasMaxLength(100000).IsRequired();
            entity.HasIndex(x => new { x.ConnectedAccountId, x.ProviderMessageId }).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.ReceivedAtUtc });
            entity.HasIndex(x => new { x.UserId, x.IsRead, x.IsArchived, x.ReceivedAtUtc });
            entity.HasIndex(x => new { x.UserId, x.Category, x.ReceivedAtUtc });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Conversation).WithMany(x => x.Messages).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ConnectedAccount).WithMany().HasForeignKey(x => x.ConnectedAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.Job).WithMany().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.JobApplication).WithMany().HasForeignKey(x => x.JobApplicationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.RecruiterContact).WithMany().HasForeignKey(x => x.RecruiterContactId).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<MessageAttachment>(entity =>
        {
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ProviderAttachmentId).HasMaxLength(500).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(500).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => new { x.UnifiedMessageId, x.ProviderAttachmentId }).IsUnique();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Message).WithMany(x => x.Attachments).HasForeignKey(x => x.UnifiedMessageId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MessageSyncCheckpoint>(entity =>
        {
            entity.Property(x => x.Cursor).HasMaxLength(1000);
            entity.HasIndex(x => x.ConnectedAccountId).IsUnique();
            entity.HasOne(x => x.ConnectedAccount).WithMany().HasForeignKey(x => x.ConnectedAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MessageWebhookEvent>(entity =>
        {
            entity.Property(x => x.ProviderEventId).HasMaxLength(500).IsRequired();
            entity.Property(x => x.ProviderAccountId).HasMaxLength(320);
            entity.HasIndex(x => new { x.Provider, x.ProviderEventId }).IsUnique();
        });
        modelBuilder.Entity<MessageDeliveryStatus>(entity =>
        {
            entity.Property(x => x.Status).HasMaxLength(40).IsRequired();
            entity.Property(x => x.ErrorCode).HasMaxLength(200);
            entity.HasIndex(x => new { x.UnifiedMessageId, x.StatusAtUtc });
            entity.HasOne(x => x.Message).WithMany(x => x.DeliveryStatuses).HasForeignKey(x => x.UnifiedMessageId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RecruiterContact>(entity =>
        {
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(320).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(50);
            entity.HasIndex(x => new { x.UserId, x.Email });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<MessageFollowUp>(entity =>
        {
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Note).HasMaxLength(2000).IsRequired();
            entity.HasIndex(x => new { x.UserId, x.State, x.RemindAtUtc });
            entity.HasIndex(x => new { x.ConversationId, x.Purpose }).IsUnique().HasFilter("[State] IN (1, 3)");
            entity.HasOne(x => x.Conversation).WithMany(x => x.FollowUps).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.JobApplication).WithMany().HasForeignKey(x => x.JobApplicationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<MessageAIAnalysis>(entity =>
        {
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Confidence).HasPrecision(5, 2);
            entity.Property(x => x.Summary).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.SuggestedReply).HasMaxLength(10000);
            entity.Property(x => x.FollowUpRecommendation).HasMaxLength(2000);
            entity.HasIndex(x => x.UnifiedMessageId).IsUnique();
            entity.HasOne(x => x.Message).WithMany().HasForeignKey(x => x.UnifiedMessageId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<GmailOAuthState>(entity =>
        {
            entity.Property(x => x.StateHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.CodeVerifier).HasMaxLength(128).IsRequired();
            entity.HasIndex(x => x.StateHash).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.ExpiresAtUtc });
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.Property(x => x.VerifiedDomain).HasMaxLength(255);
            entity.Property(x => x.LogoUrl).HasMaxLength(2048);
            entity.Property(x => x.LogoSource).HasMaxLength(500);
            entity.HasIndex(x => x.VerifiedDomain);
        });
    }
}
