using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class CandidateSkill : BaseEntity
    {
        public int CandidateProfileId { get; set; }

        public int SkillId { get; set; }

        public int ExperienceInMonths { get; set; }

        
        public ProficiencyLevel ProficiencyLevel { get; set; }
        public bool IsPrimarySkill { get; set; }

        // Navigation properties
        public CandidateProfile CandidateProfile { get; set; } = null!;

        public Skill Skill { get; set; } = null!;
    }
}
