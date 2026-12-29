
using System.ComponentModel.DataAnnotations;

namespace JobPilotAI.Application.DTOs.Candidate;

public class UpdateCandidateDto
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Phone]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public string CurrentLocation { get; set; } = string.Empty;

    [Required]
    public string PreferredLocation { get; set; } = string.Empty;

    [Range(0, 100000000)]
    public decimal ExpectedSalary { get; set; }

    [Range(0, 50)]
    public int TotalExperienceYears { get; set; }

    [Required]
    public string CurrentJobTitle { get; set; } = string.Empty;

    [StringLength(2000)]
    public string ProfessionalSummary { get; set; } = string.Empty;

    public bool IsActivelyLooking { get; set; }
}
