using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities;

public class InterviewSession : BaseEntity
{
    public int CandidateProfileId { get; set; }
    public int? JobId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string InterviewType { get; set; } = "General";
    public DateTime StartedAtUtc { get; set; }
    public CandidateProfile CandidateProfile { get; set; } = null!;
    public Job? Job { get; set; }
    public ICollection<InterviewAnswer> Answers { get; set; } = new List<InterviewAnswer>();
}
