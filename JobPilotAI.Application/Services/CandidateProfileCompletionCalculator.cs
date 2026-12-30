using JobPilotAI.Domain.Entities;

namespace JobPilotAI.Application.Services;

public static class CandidateProfileCompletionCalculator
{
    public static int Calculate(CandidateProfile candidate)
    {
        var completed = new[]
        {
            Has(candidate.FullName), Has(candidate.Email), Has(candidate.PhoneNumber),
            Has(candidate.CurrentLocation), Has(candidate.PreferredLocations) || Has(candidate.PreferredLocation),
            Has(candidate.ProfessionalSummary), candidate.TotalExperienceYears >= 0,
            Has(candidate.CurrentJobTitle), Has(candidate.CurrentCompany), candidate.ExpectedSalary > 0,
            candidate.NoticePeriodDays.HasValue, Has(candidate.EmploymentPreferences),
            Has(candidate.LinkedInUrl), Has(candidate.GitHubUrl), Has(candidate.PortfolioUrl)
        };

        return (int)Math.Round(completed.Count(value => value) * 100d / completed.Length, MidpointRounding.AwayFromZero);
    }

    private static bool Has(string? value) => !string.IsNullOrWhiteSpace(value);
}
