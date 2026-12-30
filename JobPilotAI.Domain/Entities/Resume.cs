using JobPilotAI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class Resume : BaseEntity
    {
        public int CandidateProfileId { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string FilePath { get; set; } = string.Empty;

        public string ContentHashSha256 { get; set; } = string.Empty;

        public string ExtractedStructuredDataJson { get; set; } = string.Empty;

        public string FileType { get; set; } = string.Empty;

        public string ExtractedText { get; set; } = string.Empty;

        public bool IsDefault { get; set; }

        public bool IsDeleted { get; set; }

        public bool IsTailored { get; set; }

        public string? TailoredForJobTitle { get; set; }

        // Navigation property
        public CandidateProfile CandidateProfile { get; set; } = null!;
    }
}
