using JobPilotAI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class Company : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string Website { get; set; } = string.Empty;

        public string CareersPageUrl { get; set; } = string.Empty;

        public string Industry { get; set; } = string.Empty;

        public string Headquarters { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}
