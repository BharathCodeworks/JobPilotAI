using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities
{
    public class CandidateProfile : BaseEntity
    {
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string CurrentLocation { get; set; } = string.Empty;

        public string PreferredLocation { get; set; } = string.Empty;

        public string PreferredLocations { get; set; } = string.Empty;

        public decimal ExpectedSalary { get; set; }

        public int TotalExperienceYears { get; set; }

        public string CurrentJobTitle { get; set; } = string.Empty;

        public string CurrentCompany { get; set; } = string.Empty;

        public string ProfessionalSummary { get; set; } = string.Empty;

        public bool IsActivelyLooking { get; set; } = true;

        public int? NoticePeriodDays { get; set; }

        public string EmploymentPreferences { get; set; } = string.Empty;

        public string LinkedInUrl { get; set; } = string.Empty;

        public string GitHubUrl { get; set; } = string.Empty;

        public string PortfolioUrl { get; set; } = string.Empty;

        public bool IsDeleted { get; set; }

        public DateTime? DeletedAtUtc { get; set; }

        // Nullable so existing profiles can be migrated without data loss.
        public string? UserId { get; set; }

        public ICollection<CandidateSkill> Skills { get; set; } = new List<CandidateSkill>();
    }
}
