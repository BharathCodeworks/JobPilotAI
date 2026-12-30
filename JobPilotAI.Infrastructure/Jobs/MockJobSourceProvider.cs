using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Infrastructure.Jobs;

public sealed class MockJobSourceProvider : IJobSourceProvider
{
    public string Name => "DevelopmentMock";
    public bool IsConfigured => true;
    public bool IsMock => true;
    public string Status => "Configured development mock; results are synthetic.";

    public Task<IReadOnlyList<ProviderJob>> FetchAsync(CancellationToken cancellationToken = default)
    {
        var job = new JobUpsertDto
        {
            JobTitle = "Software Engineer (.NET)",
            CompanyName = "JobPilot Sample Company",
            Location = "Remote",
            JobDescription = "Development-only synthetic role for validating job ingestion.",
            RequiredSkills = "C#, ASP.NET Core, SQL Server",
            MinSalary = 1000000,
            MaxSalary = 1800000,
            ExperienceRequired = 3,
            JobUrl = "https://example.invalid/jobpilot-dev-sample",
            Source = Name,
            SourceJobId = "sample-dotnet-001",
            WorkMode = JobWorkMode.Remote,
            EmploymentType = "FullTime",
            PostedAtUtc = DateTime.UtcNow
        };
        return Task.FromResult<IReadOnlyList<ProviderJob>>([new ProviderJob(job)]);
    }
}
