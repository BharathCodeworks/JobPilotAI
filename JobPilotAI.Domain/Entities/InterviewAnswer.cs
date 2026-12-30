using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities;

public class InterviewAnswer : BaseEntity
{
    public int InterviewSessionId { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public decimal? Score { get; set; }
    public string Feedback { get; set; } = string.Empty;
    public InterviewSession InterviewSession { get; set; } = null!;
}
