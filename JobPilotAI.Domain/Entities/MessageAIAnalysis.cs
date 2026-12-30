using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class MessageAIAnalysis : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public int UnifiedMessageId { get; set; }
    public UnifiedMessage? Message { get; set; }
    public MessageCategory Category { get; set; }
    public decimal Confidence { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? ImportantDatesJson { get; set; }
    public string? SuggestedReply { get; set; }
    public string? FollowUpRecommendation { get; set; }
    public bool IsMock { get; set; }
}
