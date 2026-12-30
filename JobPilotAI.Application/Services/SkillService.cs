using JobPilotAI.Application.DTOs.Skills;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;

namespace JobPilotAI.Application.Services;

public sealed class SkillService : ISkillService
{
    private readonly IRepository<Skill> _skills;
    private readonly IRepository<CandidateSkill> _candidateSkills;
    private readonly IRepository<CandidateProfile> _candidates;

    public SkillService(IRepository<Skill> skills, IRepository<CandidateSkill> candidateSkills, IRepository<CandidateProfile> candidates)
    {
        _skills = skills;
        _candidateSkills = candidateSkills;
        _candidates = candidates;
    }

    public async Task<IReadOnlyList<SkillDto>> SearchAsync(string? search, CancellationToken cancellationToken = default)
    {
        var value = search?.Trim();
        var items = string.IsNullOrWhiteSpace(value)
            ? await _skills.GetAllAsync(skill => skill.IsActive, cancellationToken)
            : await _skills.GetAllAsync(skill => skill.IsActive && (skill.Name.Contains(value) || skill.Category.Contains(value)), cancellationToken);
        return items.OrderBy(skill => skill.Name).Select(Map).ToArray();
    }

    public async Task<SkillDto> CreateMasterAsync(SkillUpsertDto request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var normalized = Normalize(name);
        if (await _skills.ExistsAsync(skill => skill.NormalizedName == normalized, cancellationToken))
            throw new InvalidOperationException("A skill with this name already exists.");
        var skill = new Skill { Name = name, NormalizedName = normalized, Category = request.Category.Trim(), Description = request.Description.Trim() };
        await _skills.AddAsync(skill, cancellationToken);
        await _skills.SaveChangesAsync(cancellationToken);
        return Map(skill);
    }

    public async Task<SkillDto?> UpdateMasterAsync(int id, SkillUpsertDto request, CancellationToken cancellationToken = default)
    {
        var skill = await _skills.GetByIdAsync(id, cancellationToken);
        if (skill is null) return null;
        var name = request.Name.Trim();
        var normalized = Normalize(name);
        if (await _skills.ExistsAsync(item => item.NormalizedName == normalized && item.Id != id, cancellationToken))
            throw new InvalidOperationException("A skill with this name already exists.");
        skill.Name = name;
        skill.NormalizedName = normalized;
        skill.Category = request.Category.Trim();
        skill.Description = request.Description.Trim();
        _skills.Update(skill);
        await _skills.SaveChangesAsync(cancellationToken);
        return Map(skill);
    }

    public async Task<bool> DeactivateMasterAsync(int id, CancellationToken cancellationToken = default)
    {
        var skill = await _skills.GetByIdAsync(id, cancellationToken);
        if (skill is null) return false;
        skill.IsActive = false;
        _skills.Update(skill);
        await _skills.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<CandidateSkillDto>> GetCandidateSkillsAsync(string userId, int candidateId, CancellationToken cancellationToken = default)
    {
        await EnsureCandidateOwnerAsync(userId, candidateId, cancellationToken);
        var links = await _candidateSkills.GetAllAsync(link => link.CandidateProfileId == candidateId, cancellationToken);
        var results = new List<CandidateSkillDto>();
        foreach (var link in links)
        {
            var skill = await _skills.GetByIdAsync(link.SkillId, cancellationToken);
            if (skill is not null) results.Add(Map(link, skill));
        }
        return results.OrderBy(item => item.SkillName).ToArray();
    }

    public async Task<CandidateSkillDto> AddCandidateSkillAsync(string userId, int candidateId, CandidateSkillRequestDto request, CancellationToken cancellationToken = default)
    {
        await EnsureCandidateOwnerAsync(userId, candidateId, cancellationToken);
        var skill = await _skills.GetByIdAsync(request.SkillId, cancellationToken);
        if (skill is null || !skill.IsActive) throw new KeyNotFoundException("Skill not found.");
        if (await _candidateSkills.ExistsAsync(link => link.CandidateProfileId == candidateId && link.SkillId == request.SkillId, cancellationToken))
            throw new InvalidOperationException("This skill is already associated with the candidate.");
        if (request.IsPrimarySkill) await ClearPrimaryAsync(candidateId, cancellationToken);
        var link = new CandidateSkill
        {
            CandidateProfileId = candidateId,
            SkillId = request.SkillId,
            ExperienceInMonths = checked(request.YearsOfExperience * 12 + request.AdditionalMonths),
            ProficiencyLevel = request.ProficiencyLevel,
            IsPrimarySkill = request.IsPrimarySkill
        };
        await _candidateSkills.AddAsync(link, cancellationToken);
        await _candidateSkills.SaveChangesAsync(cancellationToken);
        return Map(link, skill);
    }

    public async Task<CandidateSkillDto?> UpdateCandidateSkillAsync(string userId, int candidateId, int linkId, CandidateSkillRequestDto request, CancellationToken cancellationToken = default)
    {
        await EnsureCandidateOwnerAsync(userId, candidateId, cancellationToken);
        var link = await _candidateSkills.GetByIdAsync(linkId, cancellationToken);
        if (link is null || link.CandidateProfileId != candidateId) return null;
        var skill = await _skills.GetByIdAsync(link.SkillId, cancellationToken);
        if (skill is null) return null;
        if (request.SkillId != link.SkillId && await _candidateSkills.ExistsAsync(item => item.CandidateProfileId == candidateId && item.SkillId == request.SkillId, cancellationToken))
            throw new InvalidOperationException("This skill is already associated with the candidate.");
        var replacement = await _skills.GetByIdAsync(request.SkillId, cancellationToken);
        if (replacement is null || !replacement.IsActive) throw new KeyNotFoundException("Skill not found.");
        if (request.IsPrimarySkill) await ClearPrimaryAsync(candidateId, cancellationToken, linkId);
        link.SkillId = request.SkillId;
        link.ExperienceInMonths = checked(request.YearsOfExperience * 12 + request.AdditionalMonths);
        link.ProficiencyLevel = request.ProficiencyLevel;
        link.IsPrimarySkill = request.IsPrimarySkill;
        _candidateSkills.Update(link);
        await _candidateSkills.SaveChangesAsync(cancellationToken);
        return Map(link, replacement);
    }

    public async Task<bool> RemoveCandidateSkillAsync(string userId, int candidateId, int linkId, CancellationToken cancellationToken = default)
    {
        await EnsureCandidateOwnerAsync(userId, candidateId, cancellationToken);
        var link = await _candidateSkills.GetByIdAsync(linkId, cancellationToken);
        if (link is null || link.CandidateProfileId != candidateId) return false;
        _candidateSkills.Delete(link);
        await _candidateSkills.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureCandidateOwnerAsync(string userId, int candidateId, CancellationToken cancellationToken)
    {
        var candidate = await _candidates.GetByIdAsync(candidateId, cancellationToken);
        if (candidate is null || candidate.IsDeleted) throw new KeyNotFoundException("Candidate profile not found.");
        if (!string.Equals(candidate.UserId, userId, StringComparison.Ordinal)) throw new CandidateAccessDeniedException();
    }

    private async Task ClearPrimaryAsync(int candidateId, CancellationToken cancellationToken, int? exceptId = null)
    {
        var links = await _candidateSkills.GetAllAsync(link => link.CandidateProfileId == candidateId && link.IsPrimarySkill && link.Id != exceptId, cancellationToken);
        foreach (var link in links) { link.IsPrimarySkill = false; _candidateSkills.Update(link); }
    }

    private static string Normalize(string name) => string.Join(' ', name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    private static SkillDto Map(Skill skill) => new(skill.Id, skill.Name, skill.Category, skill.Description);
    private static CandidateSkillDto Map(CandidateSkill link, Skill skill) => new(link.Id, skill.Id, skill.Name, skill.Category, link.ExperienceInMonths, link.ProficiencyLevel, link.IsPrimarySkill);
}
