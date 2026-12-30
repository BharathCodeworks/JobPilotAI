using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.DTOs.Skills;
using JobPilotAI.Application.DTOs.Workspace;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.Services;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;
using JobPilotAI.Infrastructure.Persistence;
using JobPilotAI.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace JobPilotAI.Application.Tests;

public sealed class BackendServiceTests
{
    [Fact]
    public async Task SkillMaster_NormalizesNamesAndRejectsDuplicates()
    {
        var skills = new InMemoryRepository<Skill>();
        var service = new SkillService(skills, new InMemoryRepository<CandidateSkill>(), new InMemoryRepository<CandidateProfile>());
        await service.CreateMasterAsync(new SkillUpsertDto { Name = "  ASP.NET   Core ", Category = "Backend" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateMasterAsync(new SkillUpsertDto { Name = "asp.net core", Category = "Backend" }));
    }

    [Fact]
    public async Task CandidateSkill_RejectsCrossUserMutation()
    {
        var candidates = new InMemoryRepository<CandidateProfile>(new CandidateProfile { UserId = "owner" });
        var service = new SkillService(new InMemoryRepository<Skill>(new Skill { Name = "C#", NormalizedName = "C#", IsActive = true }), new InMemoryRepository<CandidateSkill>(), candidates);

        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.AddCandidateSkillAsync("intruder", 1, new CandidateSkillRequestDto { SkillId = 1 }));
    }

    [Fact]
    public async Task JobService_RejectsDuplicateSourceIdentifier()
    {
        var jobs = new InMemoryRepository<Job>(new Job { Source = "Board", SourceJobId = "abc" });
        var service = new JobService(jobs, new InMemoryRepository<Company>(), new InMemoryRepository<JobSkill>(), new InMemoryRepository<Skill>());
        var request = new JobUpsertDto { JobTitle = "Backend Engineer", CompanyName = "Example", JobDescription = "Role details", Source = "Board", SourceJobId = "abc" };

        await Assert.ThrowsAsync<DuplicateJobException>(() => service.CreateAsync(request));
    }

    [Fact]
    public async Task CompanyVerification_RejectsMismatchedDomainsAndForeignLogoHosts()
    {
        var companies = new InMemoryRepository<Company>();
        var service = new JobService(new InMemoryRepository<Job>(), companies, new InMemoryRepository<JobSkill>(), new InMemoryRepository<Skill>());
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateCompanyAsync(new CompanyUpsertDto
        {
            Name = "Example", Website = "https://example.com", CareersPageUrl = "https://example.com/jobs",
            VerifiedDomain = "sender-attacker.test"
        }));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateCompanyAsync(new CompanyUpsertDto
        {
            Name = "Example", Website = "https://example.com", CareersPageUrl = "https://example.com/jobs",
            LogoUrl = "https://untrusted.test/logo.png", LogoSource = "https://untrusted.test"
        }));
        var created = await service.CreateCompanyAsync(new CompanyUpsertDto
        {
            Name = "Example", Website = "https://example.com", CareersPageUrl = "https://example.com/jobs",
            VerifiedDomain = "example.com", LogoUrl = "https://example.com/assets/logo.png", LogoSource = "https://example.com/about"
        });
        Assert.Equal("example.com", created.VerifiedDomain);
        Assert.True(created.LogoVerified);
    }

    [Fact]
    public async Task JobMatching_ReturnsSkillsAndCompatibilityDetails()
    {
        var candidate = new CandidateProfile { UserId = "owner", TotalExperienceYears = 5, CurrentLocation = "Bengaluru", ExpectedSalary = 1000000 };
        var candidateSkills = new InMemoryRepository<CandidateSkill>(new CandidateSkill { CandidateProfileId = 1, SkillId = 1 }, new CandidateSkill { CandidateProfileId = 1, SkillId = 2 });
        var skillRepo = new InMemoryRepository<Skill>(new Skill { Name = "C#", NormalizedName = "C#" }, new Skill { Name = "SQL", NormalizedName = "SQL" }, new Skill { Name = "Angular", NormalizedName = "ANGULAR" });
        var job = new Job { JobTitle = "Software Engineer", CompanyName = "Example", Location = "Bengaluru", WorkMode = JobWorkMode.Onsite, Status = JobStatus.Open, IsActive = true, ExperienceRequired = 3, MinSalary = 900000, MaxSalary = 1500000 };
        var jobSkills = new InMemoryRepository<JobSkill>(new JobSkill { JobId = 1, SkillId = 1, IsRequired = true }, new JobSkill { JobId = 1, SkillId = 2, IsRequired = true }, new JobSkill { JobId = 1, SkillId = 3, IsRequired = true });
        var service = new JobMatchingService(new InMemoryRepository<CandidateProfile>(candidate), candidateSkills, skillRepo,
            new InMemoryRepository<Job>(job), jobSkills, new InMemoryRepository<JobMatch>());

        var result = await service.MatchAsync("owner", 1, 1);

        Assert.Equal(66.67m, result.SkillsMatchPercent);
        Assert.Contains("ANGULAR", result.MissingRequiredSkills);
        Assert.True(result.OverallScore > 0);
        Assert.Contains("location", result.Explanation);
    }

    [Fact]
    public async Task CandidateDelete_SoftDeletesOwnedProfile()
    {
        var candidate = new CandidateProfile { UserId = "owner" };
        var repository = new InMemoryRepository<CandidateProfile>(candidate);
        var service = new CandidateProfileService(repository);

        Assert.True(await service.DeleteAsync(1, "owner"));
        Assert.True(candidate.IsDeleted);
        Assert.NotNull(candidate.DeletedAtUtc);
    }

    [Fact]
    public async Task CandidateProfile_RejectsCrossUserReadUpdateAndDelete()
    {
        var repository = new InMemoryRepository<CandidateProfile>(new CandidateProfile { UserId = "owner" });
        var service = new CandidateProfileService(repository);
        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.GetByIdAsync(1, "intruder"));
        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.UpdateAsync(1, new JobPilotAI.Application.DTOs.Candidate.UpdateCandidateDto(), "intruder"));
        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.DeleteAsync(1, "intruder"));
    }

    [Fact]
    public async Task ResumeDownload_RejectsCrossUserBeforeStorageRead()
    {
        var storage = new NoOpResumeStorage();
        var service = new ResumeService(new InMemoryRepository<Resume>(),
            new InMemoryRepository<CandidateProfile>(new CandidateProfile { UserId = "owner" }), storage, new NoOpResumeExtractor());
        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.DownloadAsync("intruder", 1, 1));
        Assert.False(storage.OpenReadCalled);
    }

    [Fact]
    public async Task ApplicationCreate_RollsBackApplicationAndHistoryWhenSaveFails()
    {
        var database = $"application-create-{Guid.NewGuid():N}";
        await SeedApplicationDatabase(database);
        await using (var context = CreateContext(database, new FailSaveInterceptor()))
        {
            var service = CreateTrackingService(context);
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync("owner", 1,
                new ApplicationRequest(1, ApplicationStatus.Applied, "Platform", null, null)));
        }
        await using var verify = CreateContext(database);
        Assert.Empty(await verify.JobApplications.IgnoreQueryFilters().ToListAsync());
        Assert.Empty(await verify.ApplicationStatusHistory.ToListAsync());
    }

    [Fact]
    public async Task ApplicationStatusUpdate_RollsBackStatusAndHistoryWhenSaveFails()
    {
        var database = $"application-update-{Guid.NewGuid():N}";
        await SeedApplicationDatabase(database, includeApplication: true);
        await using (var context = CreateContext(database, new FailSaveInterceptor()))
        {
            var service = CreateTrackingService(context);
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateStatusAsync("owner", 1, 1,
                new ApplicationStatusRequest(ApplicationStatus.InterviewScheduled, "interview", null)));
        }
        await using var verify = CreateContext(database);
        var app = await verify.JobApplications.SingleAsync();
        Assert.Equal(ApplicationStatus.Applied, app.ApplicationStatus);
        Assert.Single(await verify.ApplicationStatusHistory.ToListAsync());
    }

    [Fact]
    public async Task ApplicationTracking_RejectsDuplicateJobApplication()
    {
        var candidates = new InMemoryRepository<CandidateProfile>(new CandidateProfile { UserId = "owner" });
        var jobs = new InMemoryRepository<Job>(new Job { JobTitle = "Engineer" });
        var applications = new InMemoryRepository<JobApplication>(new JobApplication { CandidateProfileId = 1, JobId = 1 });
        var service = new ApplicationTrackingService(candidates, jobs, applications,
            new InMemoryRepository<ApplicationStatusHistory>(), new InMemoryRepository<Resume>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync("owner", 1,
            new ApplicationRequest(1, ApplicationStatus.Applied, "Platform", null, null)));
    }

    [Fact]
    public async Task ApplicationTracking_RejectsCrossUserListAndStatusUpdate()
    {
        var service = new ApplicationTrackingService(
            new InMemoryRepository<CandidateProfile>(new CandidateProfile { UserId = "owner" }),
            new InMemoryRepository<Job>(new Job { JobTitle = "Engineer" }),
            new InMemoryRepository<JobApplication>(new JobApplication { CandidateProfileId = 1, JobId = 1 }),
            new InMemoryRepository<ApplicationStatusHistory>(), new InMemoryRepository<Resume>());
        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.ListAsync("intruder", 1, null));
        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.UpdateStatusAsync("intruder", 1, 1,
            new ApplicationStatusRequest(ApplicationStatus.Rejected, "no", null)));
    }

    [Fact]
    public async Task ResumeUpload_RejectsUnsupportedExtensionBeforeStorage()
    {
        var service = new ResumeService(new InMemoryRepository<Resume>(),
            new InMemoryRepository<CandidateProfile>(new CandidateProfile { UserId = "owner" }),
            new NoOpResumeStorage(), new NoOpResumeExtractor());

        await Assert.ThrowsAsync<ResumeValidationException>(() => service.UploadAsync("owner", 1,
            "resume.txt", new MemoryStream([1, 2, 3]), 3, false));
    }

    [Fact]
    public async Task NotificationService_RejectsCrossUserRead()
    {
        var service = new NotificationService(
            new InMemoryRepository<CandidateProfile>(new CandidateProfile { UserId = "owner" }),
            new InMemoryRepository<Notification>());

        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.MarkReadAsync("intruder", 1, 1));
    }

    private sealed class NoOpResumeStorage : IResumeStorage
    {
        public bool OpenReadCalled { get; private set; }
        public Task<string> SaveAsync(Stream content, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default) { OpenReadCalled = true; throw new NotImplementedException(); }
        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class NoOpResumeExtractor : IResumeTextExtractor
    {
        public Task<ResumeExtractedInfo> ExtractAsync(Stream content, string extension, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private static JobPilotDbContext CreateContext(string database, SaveChangesInterceptor? interceptor = null)
    {
        var builder = new DbContextOptionsBuilder<JobPilotDbContext>().UseInMemoryDatabase(database);
        if (interceptor is not null) builder.AddInterceptors(interceptor);
        return new JobPilotDbContext(builder.Options);
    }

    private static async Task SeedApplicationDatabase(string database, bool includeApplication = false)
    {
        await using var context = CreateContext(database);
        await context.Database.EnsureCreatedAsync();
        context.CandidateProfiles.Add(new CandidateProfile { UserId = "owner", Email = "owner@example.com" });
        context.Jobs.Add(new Job { JobTitle = "Engineer", CompanyName = "Example" });
        if (includeApplication)
        {
            context.JobApplications.Add(new JobApplication
            {
                CandidateProfileId = 1, JobId = 1, ApplicationStatus = ApplicationStatus.Applied,
                StatusHistory = [new ApplicationStatusHistory { Status = ApplicationStatus.Applied, ChangedAtUtc = DateTime.UtcNow }]
            });
        }
        await context.SaveChangesAsync();
    }

    private static ApplicationTrackingService CreateTrackingService(JobPilotDbContext context) => new(
        new Repository<CandidateProfile>(context), new Repository<Job>(context), new Repository<JobApplication>(context),
        new Repository<ApplicationStatusHistory>(context), new Repository<Resume>(context));

    private sealed class FailSaveInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            => ValueTask.FromException<InterceptionResult<int>>(new InvalidOperationException("Simulated save failure."));
    }
}
