using JobPilotAI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class JobMatch : BaseEntity
    {
        public int CandidateProfileId { get; set; }

        public int JobId { get; set; }

        public decimal MatchScore { get; set; }

        public string MatchingSkills { get; set; } = string.Empty;

        public string MissingSkills { get; set; } = string.Empty;

        public string MatchExplanation { get; set; } = string.Empty;

        public bool IsRecommended { get; set; }

        // Navigation properties
        public CandidateProfile CandidateProfile { get; set; } = null!;

        public Job Job { get; set; } = null!;
    }
}
