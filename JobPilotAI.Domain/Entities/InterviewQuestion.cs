using JobPilotAI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class InterviewQuestion : BaseEntity
    {
        public string CompanyName { get; set; } = string.Empty;

        public string JobRole { get; set; } = string.Empty;

        public string Question { get; set; } = string.Empty;

        public string Answer { get; set; } = string.Empty;

        public string Topic { get; set; } = string.Empty;

        public string DifficultyLevel { get; set; } = string.Empty;

        public string Source { get; set; } = string.Empty;

        public bool IsVerified { get; set; }

        public DateTime? LastUpdatedAt { get; set; }
    }
}
