using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class MessageWebhookEvent : BaseEntity
{
    public MessageProvider Provider { get; set; }
    public string ProviderEventId { get; set; } = string.Empty;
    public string? ProviderAccountId { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public bool Processed { get; set; }
    public string? ErrorCode { get; set; }
}
