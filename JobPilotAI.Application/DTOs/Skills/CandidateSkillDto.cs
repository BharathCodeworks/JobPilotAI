using System.ComponentModel.DataAnnotations;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Application.DTOs.Skills;

public sealed class CandidateSkillRequestDto
{
    [Range(1, int.MaxValue)] public int SkillId { get; init; }
    [Range(0, 600)] public int YearsOfExperience { get; init; }
    [Range(0, 11)] public int AdditionalMonths { get; init; }
    [EnumDataType(typeof(ProficiencyLevel))] public ProficiencyLevel ProficiencyLevel { get; init; } = ProficiencyLevel.Beginner;
    public bool IsPrimarySkill { get; init; }
}

public sealed record CandidateSkillDto(int Id, int SkillId, string SkillName, string Category,
    int ExperienceInMonths, ProficiencyLevel ProficiencyLevel, bool IsPrimarySkill);

public sealed class SkillUpsertDto
{
    [Required, StringLength(200, MinimumLength = 1)] public string Name { get; init; } = string.Empty;
    [Required, StringLength(100)] public string Category { get; init; } = string.Empty;
    [StringLength(1000)] public string Description { get; init; } = string.Empty;
}
