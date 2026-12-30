namespace JobPilotAI.Application.DTOs.Matches;

public sealed record JobMatchDto(int JobId, string JobTitle, string CompanyName, decimal OverallScore,
    decimal SkillsMatchPercent, decimal ExperienceCompatibility, decimal LocationCompatibility,
    decimal SalaryCompatibility, IReadOnlyList<string> MatchedSkills,
    IReadOnlyList<string> MissingRequiredSkills, string Explanation);
