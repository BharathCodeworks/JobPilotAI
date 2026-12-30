using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public class ApplicationStatusHistory : BaseEntity
{
    public int JobApplicationId { get; set; }
    public ApplicationStatus Status { get; set; }
    public string? Note { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public JobApplication JobApplication { get; set; } = null!;
}
