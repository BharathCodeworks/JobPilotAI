using JobPilotAI.Application.DTOs.Common;
using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Application.Services;

public sealed class JobService : IJobService
{
    private readonly IRepository<Job> _jobs;
    private readonly IRepository<Company> _companies;
    private readonly IRepository<JobSkill> _jobSkills;
    private readonly IRepository<Skill> _skills;

    public JobService(IRepository<Job> jobs, IRepository<Company> companies, IRepository<JobSkill> jobSkills, IRepository<Skill> skills)
    { _jobs = jobs; _companies = companies; _jobSkills = jobSkills; _skills = skills; }

    public async Task<JobResponseDto> CreateAsync(JobUpsertDto request, CancellationToken cancellationToken = default)
    {
        await EnsureCompanyExistsAsync(request.CompanyId, cancellationToken);
        await EnsureSkillsExistAsync(request.RequiredSkillIds.Concat(request.PreferredSkillIds), cancellationToken);
        var normalizedUrl = NormalizeUrl(request.JobUrl);
        if ((!string.IsNullOrWhiteSpace(request.SourceJobId) && await _jobs.ExistsAsync(job => job.Source == request.Source.Trim() && job.SourceJobId == request.SourceJobId, cancellationToken))
            || (normalizedUrl is not null && await _jobs.ExistsAsync(job => job.NormalizedSourceUrl == normalizedUrl, cancellationToken)))
            throw new DuplicateJobException();
        var job = new Job();
        Apply(job, request, normalizedUrl);
        await _jobs.AddAsync(job, cancellationToken);
        await _jobs.SaveChangesAsync(cancellationToken);
        await SaveJobSkillsAsync(job.Id, request, cancellationToken);
        return await MapAsync(job, cancellationToken);
    }

    public async Task<JobResponseDto?> UpdateAsync(int id, JobUpsertDto request, CancellationToken cancellationToken = default)
    {
        var job = await _jobs.GetByIdAsync(id, cancellationToken);
        if (job is null) return null;
        await EnsureCompanyExistsAsync(request.CompanyId, cancellationToken);
        await EnsureSkillsExistAsync(request.RequiredSkillIds.Concat(request.PreferredSkillIds), cancellationToken);
        var normalizedUrl = NormalizeUrl(request.JobUrl);
        if ((!string.IsNullOrWhiteSpace(request.SourceJobId) && await _jobs.ExistsAsync(item => item.Id != id && item.Source == request.Source.Trim() && item.SourceJobId == request.SourceJobId, cancellationToken))
            || (normalizedUrl is not null && await _jobs.ExistsAsync(item => item.Id != id && item.NormalizedSourceUrl == normalizedUrl, cancellationToken)))
            throw new DuplicateJobException();
        Apply(job, request, normalizedUrl);
        _jobs.Update(job);
        foreach (var link in await _jobSkills.GetAllAsync(item => item.JobId == id, cancellationToken)) _jobSkills.Delete(link);
        await SaveJobSkillsAsync(id, request, cancellationToken);
        await _jobs.SaveChangesAsync(cancellationToken);
        return await MapAsync(job, cancellationToken);
    }

    public async Task<JobResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var job = await _jobs.GetByIdAsync(id, cancellationToken);
        return job is null || job.Status == JobStatus.Archived ? null : await MapAsync(job, cancellationToken);
    }

    public async Task<PagedResult<JobResponseDto>> SearchAsync(JobSearchRequestDto request, CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var search = request.Search?.Trim();
        var location = request.Location?.Trim();
        HashSet<int>? skillJobIds = null;
        if (!string.IsNullOrWhiteSpace(request.Skill))
        {
            var normalized = Normalize(request.Skill);
            var matchingSkills = await _skills.GetAllAsync(skill => skill.IsActive && skill.NormalizedName.Contains(normalized), cancellationToken);
            var ids = matchingSkills.Select(skill => skill.Id).ToArray();
            skillJobIds = (await _jobSkills.GetAllAsync(link => ids.Contains(link.SkillId), cancellationToken)).Select(link => link.JobId).ToHashSet();
        }
        var result = await _jobs.GetPagedAsync(pageNumber, pageSize, job =>
            job.IsActive && job.Status == JobStatus.Open
            && (!request.CompanyId.HasValue || job.CompanyId == request.CompanyId.Value)
            && (string.IsNullOrEmpty(location) || job.Location.Contains(location))
            && (!request.MaximumExperience.HasValue || (job.ExperienceRequired.HasValue && job.ExperienceRequired.Value <= request.MaximumExperience.Value))
            && (!request.MinimumSalary.HasValue || (job.MaxSalary.HasValue && job.MaxSalary.Value >= request.MinimumSalary.Value))
            && (!request.MaximumSalary.HasValue || (job.MinSalary.HasValue && job.MinSalary.Value <= request.MaximumSalary.Value))
            && (!request.WorkMode.HasValue || job.WorkMode == request.WorkMode.Value)
            && (string.IsNullOrEmpty(search) || job.JobTitle.Contains(search) || job.CompanyName.Contains(search) || job.JobDescription.Contains(search))
            && (skillJobIds == null || skillJobIds.Contains(job.Id)), cancellationToken);
        var items = new List<JobResponseDto>();
        foreach (var job in result.Items) items.Add(await MapAsync(job, cancellationToken));
        return new PagedResult<JobResponseDto> { Items = items, PageNumber = pageNumber, PageSize = pageSize, TotalRecords = result.TotalCount, TotalPages = (int)Math.Ceiling(result.TotalCount / (double)pageSize) };
    }

    public async Task<bool> ArchiveAsync(int id, CancellationToken cancellationToken = default)
    {
        var job = await _jobs.GetByIdAsync(id, cancellationToken);
        if (job is null) return false;
        job.IsActive = false;
        job.Status = JobStatus.Archived;
        _jobs.Update(job);
        await _jobs.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<CompanyDto>> GetCompaniesAsync(string? search, CancellationToken cancellationToken = default)
    {
        var term = search?.Trim();
        var items = string.IsNullOrWhiteSpace(term)
            ? await _companies.GetAllAsync(company => company.IsActive, cancellationToken)
            : await _companies.GetAllAsync(company => company.IsActive && company.Name.Contains(term), cancellationToken);
        return items.OrderBy(company => company.Name).Select(Map).ToArray();
    }

    public async Task<CompanyDto> CreateCompanyAsync(CompanyUpsertDto request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var normalized = Normalize(name);
        if (await _companies.ExistsAsync(company => company.NormalizedName == normalized, cancellationToken))
            throw new InvalidOperationException("A company with this name already exists.");
        var website=request.Website.Trim();var websiteHost=CompanyVerification.HttpsHost(website);var verifiedDomain=CompanyVerification.NormalizeDomain(request.VerifiedDomain);var logoUrl=request.LogoUrl?.Trim();var logoSource=request.LogoSource?.Trim();
        if(!string.IsNullOrWhiteSpace(request.VerifiedDomain)&&(websiteHost is null||!string.Equals(verifiedDomain,websiteHost,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("A verified company domain must match the HTTPS company website host.");
        var hasLogo=!string.IsNullOrWhiteSpace(logoUrl);
        if(hasLogo&&(websiteHost is null||string.IsNullOrWhiteSpace(logoSource)||!string.Equals(CompanyVerification.HttpsHost(logoUrl),websiteHost,StringComparison.OrdinalIgnoreCase)||!string.Equals(CompanyVerification.HttpsHost(logoSource),websiteHost,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("A company logo and its source must both use the HTTPS company website host.");
        var company = new Company { Name = name, NormalizedName = normalized, Website = website, CareersPageUrl = request.CareersPageUrl.Trim(), Industry = request.Industry.Trim(), Headquarters = request.Headquarters.Trim(), Description = request.Description.Trim(), VerifiedDomain=string.IsNullOrWhiteSpace(request.VerifiedDomain)?null:websiteHost,LogoUrl=hasLogo?logoUrl:null,LogoSource=hasLogo?logoSource:null,LogoVerifiedAtUtc=hasLogo?DateTime.UtcNow:null };
        await _companies.AddAsync(company, cancellationToken);
        await _companies.SaveChangesAsync(cancellationToken);
        return Map(company);
    }

    public async Task<bool> DeactivateCompanyAsync(int id, CancellationToken cancellationToken = default)
    {
        var company = await _companies.GetByIdAsync(id, cancellationToken);
        if (company is null) return false;
        company.IsActive = false;
        _companies.Update(company);
        await _companies.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task SaveJobSkillsAsync(int jobId, JobUpsertDto request, CancellationToken cancellationToken)
    {
        foreach (var id in request.RequiredSkillIds.Distinct()) await _jobSkills.AddAsync(new JobSkill { JobId = jobId, SkillId = id, IsRequired = true }, cancellationToken);
        foreach (var id in request.PreferredSkillIds.Except(request.RequiredSkillIds).Distinct()) await _jobSkills.AddAsync(new JobSkill { JobId = jobId, SkillId = id, IsRequired = false }, cancellationToken);
    }

    private async Task EnsureSkillsExistAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
    {
        var requested = ids.Distinct().ToArray();
        if (requested.Length == 0) return;
        var active = await _skills.GetAllAsync(skill => skill.IsActive && requested.Contains(skill.Id), cancellationToken);
        if (active.Count() != requested.Length) throw new KeyNotFoundException("One or more skills were not found.");
    }

    private async Task EnsureCompanyExistsAsync(int? companyId, CancellationToken cancellationToken)
    {
        if (!companyId.HasValue) return;
        var company = await _companies.GetByIdAsync(companyId.Value, cancellationToken);
        if (company is null || !company.IsActive) throw new KeyNotFoundException("Company was not found.");
    }

    private async Task<JobResponseDto> MapAsync(Job job, CancellationToken cancellationToken)
    {
        var links = await _jobSkills.GetAllAsync(link => link.JobId == job.Id, cancellationToken);
        return new JobResponseDto(job.Id, job.JobTitle, job.CompanyName, job.CompanyId, job.Location, job.JobDescription, job.RequiredSkills, job.PreferredSkills, job.MinSalary, job.MaxSalary, job.ExperienceRequired, job.JobUrl, job.Source, job.SourceJobId, job.WorkMode, job.EmploymentType, job.PostedAtUtc, job.ApplicationDeadline, job.Status, job.IsActive,
            links.Where(link => link.IsRequired).Select(link => link.SkillId).ToArray(), links.Where(link => !link.IsRequired).Select(link => link.SkillId).ToArray());
    }

    private static void Apply(Job job, JobUpsertDto request, string? normalizedUrl)
    {
        job.JobTitle = request.JobTitle.Trim(); job.CompanyName = request.CompanyName.Trim(); job.CompanyId = request.CompanyId;
        job.Location = request.Location.Trim(); job.JobDescription = request.JobDescription.Trim(); job.RequiredSkills = request.RequiredSkills.Trim(); job.PreferredSkills = request.PreferredSkills.Trim();
        job.MinSalary = request.MinSalary; job.MaxSalary = request.MaxSalary; job.ExperienceRequired = request.ExperienceRequired; job.JobUrl = request.JobUrl.Trim();
        job.Source = request.Source.Trim(); job.SourceJobId = request.SourceJobId?.Trim(); job.NormalizedSourceUrl = normalizedUrl; job.WorkMode = request.WorkMode;
        job.EmploymentType = request.EmploymentType.Trim(); job.PostedAtUtc = request.PostedAtUtc?.ToUniversalTime(); job.ApplicationDeadline = request.ApplicationDeadline?.ToUniversalTime();
        job.Status = request.Status; job.IsActive = request.Status != JobStatus.Archived;
    }

    private static string? NormalizeUrl(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().TrimEnd('/').ToUpperInvariant();
    private static string Normalize(string value) => string.Join(' ', value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    private static CompanyDto Map(Company company) => new(company.Id, company.Name, company.Website, company.CareersPageUrl, company.Industry, company.Headquarters, company.Description, company.IsActive,CompanyVerification.VerifiedWebsiteDomain(company),CompanyVerification.HasVerifiedLogo(company)?company.LogoUrl:null,CompanyVerification.HasVerifiedLogo(company));
}
