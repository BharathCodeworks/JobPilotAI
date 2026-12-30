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

        public string NormalizedName { get; set; } = string.Empty;

        public string? Source { get; set; }

        public string? SourceCompanyId { get; set; }

        public string Website { get; set; } = string.Empty;

        public string CareersPageUrl { get; set; } = string.Empty;

        public string Industry { get; set; } = string.Empty;

        public string Headquarters { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string? VerifiedDomain { get; set; }

        public string? LogoUrl { get; set; }

        public string? LogoSource { get; set; }

        public DateTime? LogoVerifiedAtUtc { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
