using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities;

public class JobIngestionRun : BaseEntity
{
    public string Provider { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public bool Succeeded { get; set; }
    public int JobsFound { get; set; }
    public string? ErrorSummary { get; set; }
}
