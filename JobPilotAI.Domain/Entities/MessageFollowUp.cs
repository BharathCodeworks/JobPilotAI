using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class MessageFollowUp : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public int ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
    public int? JobApplicationId { get; set; }
    public JobApplication? JobApplication { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public DateTime RemindAtUtc { get; set; }
    public FollowUpState State { get; set; } = FollowUpState.Pending;
    public DateTime? CompletedAtUtc { get; set; }
}
