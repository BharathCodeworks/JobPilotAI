using System.ComponentModel.DataAnnotations;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Application.DTOs.Jobs;

public sealed class JobUpsertDto
{
    [Required, StringLength(200)] public string JobTitle { get; init; } = string.Empty;
    [Required, StringLength(300)] public string CompanyName { get; init; } = string.Empty;
    [StringLength(300)] public string Location { get; init; } = string.Empty;
    [Required, StringLength(50000)] public string JobDescription { get; init; } = string.Empty;
    [StringLength(5000)] public string RequiredSkills { get; init; } = string.Empty;
    [StringLength(5000)] public string PreferredSkills { get; init; } = string.Empty;
    [Range(0, 100000000)] public decimal? MinSalary { get; init; }
    [Range(0, 100000000)] public decimal? MaxSalary { get; init; }
    [Range(0, 80)] public int? ExperienceRequired { get; init; }
    [Url, StringLength(2048)] public string JobUrl { get; init; } = string.Empty;
    [Required, StringLength(100)] public string Source { get; init; } = "Manual";
    [StringLength(250)] public string? SourceJobId { get; init; }
    [EnumDataType(typeof(JobWorkMode))] public JobWorkMode WorkMode { get; init; } = JobWorkMode.Onsite;
    [Required, StringLength(50)] public string EmploymentType { get; init; } = "FullTime";
    [EnumDataType(typeof(JobStatus))] public JobStatus Status { get; init; } = JobStatus.Open;
    public DateTime? PostedAtUtc { get; init; }
    public DateTime? ApplicationDeadline { get; init; }
    public int? CompanyId { get; init; }
    public IReadOnlyList<int> RequiredSkillIds { get; init; } = [];
    public IReadOnlyList<int> PreferredSkillIds { get; init; } = [];
}

public sealed class JobSearchRequestDto
{
    public string? Search { get; init; }
    public int? CompanyId { get; init; }
    public string? Location { get; init; }
    public int? MaximumExperience { get; init; }
    public decimal? MinimumSalary { get; init; }
    public decimal? MaximumSalary { get; init; }
    public JobWorkMode? WorkMode { get; init; }
    public string? Skill { get; init; }
    [Range(1, int.MaxValue)] public int PageNumber { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 20;
}

public sealed record JobResponseDto(int Id, string JobTitle, string CompanyName, int? CompanyId,
    string Location, string JobDescription, string RequiredSkills, string PreferredSkills,
    decimal? MinSalary, decimal? MaxSalary, int? ExperienceRequired, string JobUrl,
    string Source, string? SourceJobId, JobWorkMode WorkMode, string EmploymentType,
    DateTime? PostedAtUtc, DateTime? ApplicationDeadline, JobStatus Status, bool IsActive,
    IReadOnlyList<int> RequiredSkillIds, IReadOnlyList<int> PreferredSkillIds);

public sealed record CompanyDto(int Id, string Name, string Website, string CareersPageUrl,
    string Industry, string Headquarters, string Description, bool IsActive,
    string? VerifiedDomain = null, string? LogoUrl = null, bool LogoVerified = false);

public sealed class CompanyUpsertDto
{
    [Required, StringLength(300)] public string Name { get; init; } = string.Empty;
    [Url, StringLength(2048)] public string Website { get; init; } = string.Empty;
    [Url, StringLength(2048)] public string CareersPageUrl { get; init; } = string.Empty;
    [StringLength(200)] public string Industry { get; init; } = string.Empty;
    [StringLength(300)] public string Headquarters { get; init; } = string.Empty;
    [StringLength(5000)] public string Description { get; init; } = string.Empty;
      [StringLength(255)] public string? VerifiedDomain { get; init; }
      [Url, StringLength(2048)] public string? LogoUrl { get; init; }
      [Url, StringLength(500)] public string? LogoSource { get; init; }
}

public sealed class JobAlertUpsertDto
{
    [Required, StringLength(200)] public string JobTitle { get; init; } = string.Empty;
    [StringLength(300)] public string Location { get; init; } = string.Empty;
    [Range(0, 100000000)] public decimal? MinimumSalary { get; init; }
    [Range(0, 80)] public int? MinimumExperience { get; init; }
    [StringLength(2000)] public string RequiredSkills { get; init; } = string.Empty;
}
public sealed record JobAlertDto(int Id, string JobTitle, string Location, decimal? MinimumSalary, int? MinimumExperience, string RequiredSkills, bool IsActive, DateTime? LastCheckedAtUtc);
