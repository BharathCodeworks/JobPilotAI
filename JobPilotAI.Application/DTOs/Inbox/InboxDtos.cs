using JobPilotAI.Domain.Enums;
using JobPilotAI.Application.DTOs.Common;

namespace JobPilotAI.Application.DTOs.Inbox;

public sealed record ProviderCapabilityDto(string Name, bool Available, string Status, string? Reason);
public sealed record ProviderStatusDto(MessageProvider Provider, ConnectedAccountState State, bool IsConfigured, string Status, IReadOnlyList<ProviderCapabilityDto> Capabilities);
public sealed record ConnectedAccountDto(int Id, MessageProvider Provider, ConnectedAccountState State, string DisplayName, string Address, IReadOnlyList<string> Scopes, DateTime? LastSyncedAtUtc, string? LastErrorSummary);
public sealed record InboxItemDto(int Id, int ConversationId, MessageProvider Provider, string SenderName, string SenderAddress, string Recipient, string Subject, string Preview, DateTime ReceivedAtUtc, MessageDirection Direction, bool IsRead, bool IsStarred, bool IsArchived, MessageCategory Category, int? CompanyId, string? CompanyName, int? JobId, string? JobTitle, int? JobApplicationId, string? RecruiterName, bool HasPendingFollowUp);
public sealed record AttachmentDto(int Id, string FileName, string ContentType, long SizeBytes, bool CanDownload);
public sealed record InboxAttachmentDownload(string FileName, string ContentType, byte[] Bytes);
public sealed record MessageDto(int Id, int ConversationId, MessageProvider Provider, string SenderName, string SenderAddress, string Recipient, string Subject, string BodyText, DateTime ReceivedAtUtc, MessageDirection Direction, bool IsRead, bool IsStarred, bool IsArchived, MessageCategory Category, IReadOnlyList<AttachmentDto> Attachments);
public sealed record ConversationDto(int Id, MessageProvider Provider, string ProviderConversationId, string? ProviderThreadId, string Subject, string RecruiterName, string RecruiterAddress, int? CompanyId, string? CompanyName, string? CompanyLogoUrl, int? JobId, string? JobTitle, int? JobApplicationId, string? ApplicationStatus, ConversationState State, DateTime LastMessageAtUtc, IReadOnlyList<MessageDto> Messages, DateTime? NextFollowUpAtUtc);
public sealed class InboxQueryDto
{
    public MessageProvider? Provider { get; init; }
    public MessageCategory? Category { get; init; }
    public bool? UnreadOnly { get; init; }
    public bool? StarredOnly { get; init; }
    public bool IncludeArchived { get; init; }
    public bool FollowUpOnly { get; init; }
    public string? Search { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public string Sort { get; init; } = "newest";
}
public sealed record ConnectUrlDto(string AuthorizationUrl, DateTime ExpiresAtUtc);
public sealed record ReplyRequestDto(string BodyText);
public sealed record ApplicationAssociationRequestDto(int? JobApplicationId);
public sealed record CompanyAssociationRequestDto(int? CompanyId);
public sealed record FollowUpRequestDto(int ConversationId, int? JobApplicationId, string Purpose, string? Note, DateTime RemindAtUtc);
public sealed record FollowUpDto(int Id, int ConversationId, int? JobApplicationId, string Purpose, string Note, DateTime RemindAtUtc, FollowUpState State);
public sealed record FollowUpSnoozeDto(DateTime RemindAtUtc);
public sealed record MessageAnalysisDto(int MessageId, MessageCategory Category, decimal Confidence, string Summary, IReadOnlyList<string> ImportantDates, string? SuggestedReply, string? FollowUpRecommendation, bool IsMock);
public sealed record SearchResultDto(PagedResult<InboxItemDto> Messages, IReadOnlyList<ConversationDto> Conversations);
public sealed record MessageAssociationDto(int? CompanyId, int? JobId, int? JobApplicationId, decimal Confidence, string Reason);
