using JobPilotAI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class JobAlert : BaseEntity
    {
        public int CandidateProfileId { get; set; }

        public string JobTitle { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public decimal? MinimumSalary { get; set; }

        public int? MinimumExperience { get; set; }

        public string RequiredSkills { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime? LastCheckedAt { get; set; }

        // Navigation property
        public CandidateProfile CandidateProfile { get; set; } = null!;
    }
}
