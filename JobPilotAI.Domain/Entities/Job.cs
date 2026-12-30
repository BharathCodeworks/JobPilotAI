using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class Job : BaseEntity
    {
        public string JobTitle { get; set; } = string.Empty;

        public string CompanyName { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public string JobDescription { get; set; } = string.Empty;

        public string RequiredSkills { get; set; } = string.Empty;

        public string PreferredSkills { get; set; } = string.Empty;

        public decimal? MinSalary { get; set; }

        public decimal? MaxSalary { get; set; }

        public int? ExperienceRequired { get; set; }

        public string JobUrl { get; set; } = string.Empty;

        public string Source { get; set; } = string.Empty;

        public string? SourceJobId { get; set; }

        public string? NormalizedSourceUrl { get; set; }

        public JobWorkMode WorkMode { get; set; } = JobWorkMode.Onsite;

        public string EmploymentType { get; set; } = "FullTime";

        public JobStatus Status { get; set; } = JobStatus.Open;

        public DateTime? PostedAtUtc { get; set; }

        public DateTime? ApplicationDeadline { get; set; }
        public int? CompanyId { get; set; }

        // Navigation property
        public Company? Company { get; set; }

        public ICollection<JobSkill> Skills { get; set; } = new List<JobSkill>();

        public bool IsActive { get; set; } = true;
    }
}
