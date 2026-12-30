using JobPilotAI.Application.DTOs.Common;
using JobPilotAI.Application.DTOs.Matches;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Application.Services;

public sealed class JobMatchingService : IJobMatchingService
{
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IRepository<CandidateSkill> _candidateSkills;
    private readonly IRepository<Skill> _skills;
    private readonly IRepository<Job> _jobs;
    private readonly IRepository<JobSkill> _jobSkills;
    private readonly IRepository<JobMatch> _matches;

    public JobMatchingService(IRepository<CandidateProfile> candidates, IRepository<CandidateSkill> candidateSkills,
        IRepository<Skill> skills, IRepository<Job> jobs, IRepository<JobSkill> jobSkills, IRepository<JobMatch> matches)
    { _candidates = candidates; _candidateSkills = candidateSkills; _skills = skills; _jobs = jobs; _jobSkills = jobSkills; _matches = matches; }

    public async Task<JobMatchDto> MatchAsync(string userId, int candidateId, int jobId, CancellationToken cancellationToken = default)
    {
        var candidate = await GetOwnedCandidateAsync(userId, candidateId, cancellationToken);
        var job = await _jobs.GetByIdAsync(jobId, cancellationToken) ?? throw new KeyNotFoundException("Job not found.");
        if (!job.IsActive || job.Status != JobStatus.Open) throw new KeyNotFoundException("Job not found.");
        var result = await CalculateAsync(candidate, job, cancellationToken);
        var entity = await _matches.GetAllAsync(match => match.CandidateProfileId == candidateId && match.JobId == jobId, cancellationToken);
        var existing = entity.FirstOrDefault();
        var stored = existing ?? new JobMatch { CandidateProfileId = candidateId, JobId = jobId };
        stored.MatchScore = result.OverallScore;
        stored.MatchingSkills = string.Join(", ", result.MatchedSkills);
        stored.MissingSkills = string.Join(", ", result.MissingRequiredSkills);
        stored.MatchExplanation = result.Explanation;
        stored.IsRecommended = result.OverallScore >= 70;
        if (existing is null) await _matches.AddAsync(stored, cancellationToken); else _matches.Update(stored);
        await _matches.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<PagedResult<JobMatchDto>> GetRecommendationsAsync(string userId, int candidateId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        await GetOwnedCandidateAsync(userId, candidateId, cancellationToken);
        var jobs = await _jobs.GetAllAsync(job => job.IsActive && job.Status == JobStatus.Open, cancellationToken);
        foreach (var job in jobs) await MatchAsync(userId, candidateId, job.Id, cancellationToken);
        var all = new List<(decimal Score, JobMatchDto Dto)>();
        foreach (var match in await _matches.GetAllAsync(item => item.CandidateProfileId == candidateId && item.IsRecommended, cancellationToken))
        {
            var job = await _jobs.GetByIdAsync(match.JobId, cancellationToken);
            if (job is not null && job.IsActive && job.Status == JobStatus.Open)
                all.Add((match.MatchScore, await CalculateAsync(await GetOwnedCandidateAsync(userId, candidateId, cancellationToken), job, cancellationToken)));
        }
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 100);
        var ordered = all.OrderByDescending(item => item.Score).Select(item => item.Dto).ToArray();
        return new PagedResult<JobMatchDto> { Items = ordered.Skip((int)Math.Min((long)(page - 1) * size, int.MaxValue)).Take(size).ToArray(), PageNumber = page, PageSize = size, TotalRecords = ordered.Length, TotalPages = (int)Math.Ceiling(ordered.Length / (double)size) };
    }

    private async Task<JobMatchDto> CalculateAsync(CandidateProfile candidate, Job job, CancellationToken cancellationToken)
    {
        var candidateLinks = await _candidateSkills.GetAllAsync(link => link.CandidateProfileId == candidate.Id, cancellationToken);
        var candidateSkills = new List<Skill>();
        foreach (var link in candidateLinks)
        {
            var skill = await _skills.GetByIdAsync(link.SkillId, cancellationToken);
            if (skill is not null) candidateSkills.Add(skill);
        }
        var jobLinks = await _jobSkills.GetAllAsync(link => link.JobId == job.Id, cancellationToken);
        var required = new HashSet<string>(candidateSkills.Select(skill => skill.NormalizedName), StringComparer.OrdinalIgnoreCase);
        var requiredJobSkills = new List<string>();
        foreach (var link in jobLinks.Where(link => link.IsRequired))
        {
            var skill = await _skills.GetByIdAsync(link.SkillId, cancellationToken);
            if (skill is not null) requiredJobSkills.Add(skill.NormalizedName);
        }
        if (requiredJobSkills.Count == 0)
            requiredJobSkills.AddRange(job.RequiredSkills.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries).Select(Normalize));
        var matchedNames = requiredJobSkills.Where(required.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var missing = requiredJobSkills.Where(skill => !required.Contains(skill)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var skillsPercent = requiredJobSkills.Count == 0 ? 100m : (decimal)matchedNames.Length * 100 / requiredJobSkills.Count;
        var experience = !job.ExperienceRequired.HasValue || candidate.TotalExperienceYears >= job.ExperienceRequired.Value
            ? 100m : Math.Clamp((decimal)candidate.TotalExperienceYears * 100 / Math.Max(job.ExperienceRequired.Value, 1), 0, 100);
        var locations = (candidate.PreferredLocations + ";" + candidate.PreferredLocation + ";" + candidate.CurrentLocation).Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var location = job.WorkMode == JobWorkMode.Remote || string.IsNullOrWhiteSpace(job.Location) || locations.Any(value => job.Location.Contains(value, StringComparison.OrdinalIgnoreCase)) ? 100m : 0m;
        var salary = !candidate.ExpectedSalary.Equals(0m) && job.MaxSalary.HasValue && candidate.ExpectedSalary > job.MaxSalary.Value
            ? Math.Clamp(job.MaxSalary.Value * 100 / candidate.ExpectedSalary, 0, 100) : 100m;
        var overall = Math.Round(skillsPercent * 0.50m + experience * 0.20m + location * 0.15m + salary * 0.15m, 2);
        var matched = candidateSkills.Where(skill => requiredJobSkills.Contains(skill.NormalizedName, StringComparer.OrdinalIgnoreCase)).Select(skill => skill.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var message = $"Match score {overall:0.##}/100: required skills {skillsPercent:0}%, experience {experience:0}%, location {location:0}%, salary {salary:0}%.";
        return new JobMatchDto(job.Id, job.JobTitle, job.CompanyName, overall, Math.Round(skillsPercent, 2), Math.Round(experience, 2), location, Math.Round(salary, 2), matched, missing, message);
    }

    private async Task<CandidateProfile> GetOwnedCandidateAsync(string userId, int candidateId, CancellationToken cancellationToken)
    {
        var candidate = await _candidates.GetByIdAsync(candidateId, cancellationToken);
        if (candidate is null || candidate.IsDeleted) throw new KeyNotFoundException("Candidate profile not found.");
        if (!string.Equals(candidate.UserId, userId, StringComparison.Ordinal)) throw new CandidateAccessDeniedException();
        return candidate;
    }

    private static string Normalize(string value) => string.Join(' ', value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
