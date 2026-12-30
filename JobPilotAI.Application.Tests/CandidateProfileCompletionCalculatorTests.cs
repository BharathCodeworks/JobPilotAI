using JobPilotAI.Application.Services;
using JobPilotAI.Domain.Entities;
using Xunit;

namespace JobPilotAI.Application.Tests;

public sealed class CandidateProfileCompletionCalculatorTests
{
    [Fact]
    public void Calculate_ReturnsOneHundredWhenEveryProfileFieldIsPresent()
    {
        var candidate = new CandidateProfile
        {
            FullName = "Asha Developer", Email = "asha@example.com", PhoneNumber = "1234567890",
            CurrentLocation = "Bengaluru", PreferredLocation = "Pune", PreferredLocations = "Pune",
            ProfessionalSummary = "Backend engineer", TotalExperienceYears = 5, CurrentJobTitle = "Engineer",
            CurrentCompany = "Example Co", ExpectedSalary = 1200000, NoticePeriodDays = 30,
            EmploymentPreferences = "Full time", LinkedInUrl = "https://linkedin.example/asha",
            GitHubUrl = "https://github.example/asha", PortfolioUrl = "https://asha.example"
        };

        Assert.Equal(100, CandidateProfileCompletionCalculator.Calculate(candidate));
    }

    [Fact]
    public void Calculate_UsesRoundedPercentageForPartiallyCompletedProfile()
    {
        var candidate = new CandidateProfile { FullName = "Asha Developer", Email = "asha@example.com", TotalExperienceYears = 0 };

        Assert.Equal(20, CandidateProfileCompletionCalculator.Calculate(candidate));
    }
}
