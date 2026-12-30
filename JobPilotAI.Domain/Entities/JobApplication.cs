using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class JobApplication : BaseEntity
    {
        public int CandidateProfileId { get; set; }

        public int JobId { get; set; }

       
        public ApplicationStatus ApplicationStatus { get; set; } = ApplicationStatus.Pending;

        public DateTime? AppliedAt { get; set; }

       
        public ApplicationMethod ApplicationMethod { get; set; } = ApplicationMethod.Manual;

        public string? ResumeUrl { get; set; }

        public string? CoverLetter { get; set; }

        public string? Notes { get; set; }

        public string Source { get; set; } = "Platform";

        public int? ResumeId { get; set; }

        public Resume? Resume { get; set; }

        public ICollection<ApplicationStatusHistory> StatusHistory { get; set; } = new List<ApplicationStatusHistory>();

        // Navigation properties
        public CandidateProfile CandidateProfile { get; set; } = null!;

        public Job Job { get; set; } = null!;
    }
}
