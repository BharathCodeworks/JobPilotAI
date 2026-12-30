using JobPilotAI.Application.DTOs.Common;
using JobPilotAI.Application.DTOs.Inbox;

namespace JobPilotAI.Application.Interfaces;

public interface IUnifiedInboxService
{
    IReadOnlyList<ProviderStatusDto> GetProviderStatuses();
    Task<IReadOnlyList<ConnectedAccountDto>> GetAccountsAsync(string userId, CancellationToken ct);
    Task<ConnectUrlDto> BeginGmailConnectAsync(string userId, CancellationToken ct);
    Task<ConnectedAccountDto> ConnectWhatsAppAsync(string userId, CancellationToken ct);
    Task CompleteGmailConnectAsync(string code, string state, CancellationToken ct);
    Task DisconnectAsync(string userId, int accountId, CancellationToken ct);
    Task SyncAsync(string userId, int accountId, CancellationToken ct);
    Task<PagedResult<InboxItemDto>> ListAsync(string userId, InboxQueryDto query, CancellationToken ct);
    Task<PagedResult<ConversationDto>> ListConversationsAsync(string userId, InboxQueryDto query, CancellationToken ct);
    Task<ConversationDto?> GetConversationAsync(string userId, int conversationId, CancellationToken ct);
    Task<MessageDto?> GetMessageAsync(string userId, int messageId, CancellationToken ct);
    Task<InboxAttachmentDownload?> DownloadAttachmentAsync(string userId, int messageId, int attachmentId, CancellationToken ct);
    Task SetMessageFlagAsync(string userId, int messageId, string flag, bool value, CancellationToken ct);
    Task<ConversationDto> ReplyAsync(string userId, int conversationId, string body, CancellationToken ct);
    Task AssociateApplicationAsync(string userId, int conversationId, int? applicationId, CancellationToken ct);
    Task AssociateCompanyAsync(string userId,int conversationId,int? companyId,CancellationToken ct);
    Task<MessageAnalysisDto> AnalyzeAsync(string userId, int messageId, CancellationToken ct);
    Task<string> SuggestReplyAsync(string userId, int messageId, CancellationToken ct);
    Task<string> SummarizeAsync(string userId, int conversationId, CancellationToken ct);
}

public interface IMessageFollowUpService
{
    Task<IReadOnlyList<FollowUpDto>> ListAsync(string userId, bool includeComplete, CancellationToken ct);
    Task<FollowUpDto> CreateAsync(string userId, FollowUpRequestDto request, CancellationToken ct);
    Task<FollowUpDto> UpdateAsync(string userId, int id, FollowUpRequestDto request, CancellationToken ct);
    Task CompleteAsync(string userId, int id, CancellationToken ct);
    Task SnoozeAsync(string userId, int id, DateTime reminderUtc, CancellationToken ct);
    Task DeleteAsync(string userId, int id, CancellationToken ct);
}

public interface IWhatsAppWebhookProcessor
{
    bool IsConfigured { get; }
    bool VerifySignature(string signature, string rawBody);
    Task ProcessAsync(string rawBody, CancellationToken ct);
    Task<string> VerifyChallengeAsync(string mode, string token, string challenge, CancellationToken ct);
}

public interface IMessageSyncWorkerService { Task SyncConnectedAccountsAsync(CancellationToken ct); Task SyncAccountAsync(string userId,int accountId,CancellationToken ct); }
public sealed record InboxSyncRequest(string UserId,int AccountId);
public interface IInboxSyncQueue { bool TryEnqueue(InboxSyncRequest request); IAsyncEnumerable<InboxSyncRequest> ReadAllAsync(CancellationToken ct); void Complete(InboxSyncRequest request); }
