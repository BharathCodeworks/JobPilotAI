using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class UnifiedMessage : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public int ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
    public int ConnectedAccountId { get; set; }
    public ConnectedAccount? ConnectedAccount { get; set; }
    public MessageProvider Provider { get; set; }
    public string ProviderMessageId { get; set; } = string.Empty;
    public string? ProviderThreadId { get; set; }
    public string? InternetMessageId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderAddress { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyText { get; set; } = string.Empty;
    public DateTime ReceivedAtUtc { get; set; }
    public MessageDirection Direction { get; set; }
    public bool IsRead { get; set; }
    public bool IsStarred { get; set; }
    public bool IsArchived { get; set; }
    public MessageCategory Category { get; set; } = MessageCategory.General;
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? JobId { get; set; }
    public Job? Job { get; set; }
    public int? JobApplicationId { get; set; }
    public JobApplication? JobApplication { get; set; }
    public int? RecruiterContactId { get; set; }
    public RecruiterContact? RecruiterContact { get; set; }
    public ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
    public ICollection<MessageDeliveryStatus> DeliveryStatuses { get; set; } = new List<MessageDeliveryStatus>();
}
