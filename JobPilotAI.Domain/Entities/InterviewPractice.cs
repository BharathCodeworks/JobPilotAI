using JobPilotAI.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobPilotAI.Domain.Entities
{
    public class InterviewPractice : BaseEntity
    {
        public int CandidateProfileId { get; set; }

        public string CompanyName { get; set; } = string.Empty;

        public string JobRole { get; set; } = string.Empty;

        public string InterviewType { get; set; } = string.Empty;

        public int TotalQuestions { get; set; }

        public int CorrectAnswers { get; set; }

        public decimal Score { get; set; }

        public string Feedback { get; set; } = string.Empty;

        public DateTime PracticeDate { get; set; }

        // Navigation property
        public CandidateProfile CandidateProfile { get; set; } = null!;
    }
}
