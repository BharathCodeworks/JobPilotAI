using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class Conversation : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public int ConnectedAccountId { get; set; }
    public ConnectedAccount? ConnectedAccount { get; set; }
    public MessageProvider Provider { get; set; }
    public string ProviderConversationId { get; set; } = string.Empty;
    public string? ProviderThreadId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string RecruiterName { get; set; } = string.Empty;
    public string RecruiterAddress { get; set; } = string.Empty;
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? JobId { get; set; }
    public Job? Job { get; set; }
    public int? JobApplicationId { get; set; }
    public JobApplication? JobApplication { get; set; }
    public int? RecruiterContactId { get; set; }
    public RecruiterContact? RecruiterContact { get; set; }
    public ConversationState State { get; set; } = ConversationState.Open;
    public DateTime LastMessageAtUtc { get; set; }
    public ICollection<UnifiedMessage> Messages { get; set; } = new List<UnifiedMessage>();
    public ICollection<MessageFollowUp> FollowUps { get; set; } = new List<MessageFollowUp>();
}
