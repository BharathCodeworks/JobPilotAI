namespace JobPilotAI.Application.DTOs.Candidate;

public class CandidateResponseDto
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string CurrentLocation { get; set; } = string.Empty;

    public string PreferredLocation { get; set; } = string.Empty;

    public decimal ExpectedSalary { get; set; }

    public int TotalExperienceYears { get; set; }

    public string CurrentJobTitle { get; set; } = string.Empty;

    public string ProfessionalSummary { get; set; } = string.Empty;

    public bool IsActivelyLooking { get; set; }

    public string PreferredLocations { get; set; } = string.Empty;
    public string CurrentCompany { get; set; } = string.Empty;
    public int? NoticePeriodDays { get; set; }
    public string EmploymentPreferences { get; set; } = string.Empty;
    public string LinkedInUrl { get; set; } = string.Empty;
    public string GitHubUrl { get; set; } = string.Empty;
    public string PortfolioUrl { get; set; } = string.Empty;
    public int ProfileCompletionPercent { get; set; }
}
