using System.ComponentModel.DataAnnotations;

namespace JobPilotAI.Application.DTOs.Candidate;

public sealed class CandidateSearchRequestDto
{
    public string? Search { get; init; }
    public string? Location { get; init; }
    public int? MinimumExperienceYears { get; init; }
    public int? MaximumExperienceYears { get; init; }
    public decimal? MinimumSalary { get; init; }
    public decimal? MaximumSalary { get; init; }
    [Range(1, int.MaxValue)] public int PageNumber { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 10;
}
