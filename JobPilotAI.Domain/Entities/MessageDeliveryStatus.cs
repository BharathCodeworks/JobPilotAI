using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class MessageDeliveryStatus : BaseEntity
{
    public int UnifiedMessageId { get; set; }
    public UnifiedMessage? Message { get; set; }
    public MessageProvider Provider { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StatusAtUtc { get; set; }
    public string? ErrorCode { get; set; }
}
