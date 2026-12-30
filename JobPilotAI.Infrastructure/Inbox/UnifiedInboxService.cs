using System.Text.Json;
using System.Collections.Concurrent;
using JobPilotAI.Application.Configuration;
using JobPilotAI.Application.DTOs.Common;
using JobPilotAI.Application.DTOs.Inbox;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.Services;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;
using JobPilotAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed class UnifiedInboxService : IUnifiedInboxService, IMessageSyncWorkerService
{
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> TokenRefreshLocks = new();
    private readonly JobPilotDbContext _db; private readonly GmailApiClient _gmail; private readonly WhatsAppCloudApi _whatsApp; private readonly LinkedInProviderAdapter _linkedin; private readonly IInboxSyncQueue _syncQueue; private readonly CompanyResolverService _companyResolver; private readonly MessageApplicationMatcherService _applicationMatcher; private readonly IInboxTokenProtector _protector; private readonly IAiService _ai; private readonly InboxSettings _settings; private readonly ILogger<UnifiedInboxService> _logger;
    private readonly SemaphoreSlim _syncGate = new(1, 1);
    public UnifiedInboxService(JobPilotDbContext db, GmailApiClient gmail, WhatsAppCloudApi whatsApp, LinkedInProviderAdapter linkedin, IInboxSyncQueue syncQueue, CompanyResolverService companyResolver, MessageApplicationMatcherService applicationMatcher, IInboxTokenProtector protector, IAiService ai, IOptions<InboxSettings> settings, ILogger<UnifiedInboxService> logger)
    { _db = db; _gmail = gmail; _whatsApp = whatsApp;_linkedin=linkedin; _syncQueue=syncQueue;_companyResolver=companyResolver;_applicationMatcher=applicationMatcher; _protector = protector; _ai = ai; _settings = settings.Value; _logger = logger; }

    public IReadOnlyList<ProviderStatusDto> GetProviderStatuses()
    {
        var g = _gmail.IsConfigured && _protector.IsConfigured;
        var wa = WhatsAppConfigured && _protector.IsConfigured;
        return [
            new(MessageProvider.Gmail, g ? ConnectedAccountState.NotConnected : ConnectedAccountState.NotConfigured, g, g ? "Google OAuth is available; connect an account to sync." : "Google OAuth or token encryption is not configured.", [new("Read Gmail",g,"Requires user consent for gmail.modify.",g?null:"Configure Google OAuth and Inbox:EncryptionKey."),new("Reply through Gmail",g,"Replies require gmail.send consent.",g?null:"Configure Google OAuth and Inbox:EncryptionKey.")]),
            new(MessageProvider.WhatsApp, wa ? ConnectedAccountState.NotConnected : ConnectedAccountState.NotConfigured, wa, wa ? "Official WhatsApp Cloud API is configured for the explicitly assigned account." : "WhatsApp is not configured for a user account.", [new("Receive signed webhooks",wa,"Meta Cloud API webhook signature is verified.",wa?null:"Configure Cloud API values and OwnerUserId."),new("Send text replies",wa,"Only during the 24-hour customer-service window; templates are not implemented.",wa?null:"Configure Cloud API values and OwnerUserId.")]),
            _linkedin.GetStatus(),
            new(MessageProvider.NaukriEmail, g ? ConnectedAccountState.NotConnected : ConnectedAccountState.NotConfigured, g, "Naukri recruiter notifications are parsed from verified sender domains in a connected Gmail account.", [new("Verified notification parsing",g,"Only configured sender domains with recognized job-message evidence are classified.",g?null:"Connect Gmail and configure verified sender domains.")])
        ];
    }
    public async Task<IReadOnlyList<ConnectedAccountDto>> GetAccountsAsync(string userId, CancellationToken ct)
    {
        return await _db.ConnectedAccounts.AsNoTracking().Where(x => x.UserId == userId && x.DisconnectedAtUtc == null).OrderBy(x => x.Provider).ThenBy(x => x.Address).Select(x => new ConnectedAccountDto(x.Id, x.Provider, x.State, x.DisplayName, x.Address, x.Scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries), x.LastSyncedAtUtc, x.LastErrorSummary)).ToListAsync(ct);
    }
    public async Task<ConnectedAccountDto> ConnectWhatsAppAsync(string userId,CancellationToken ct)
    {
        if(!WhatsAppConfigured||!_protector.IsConfigured)throw new InvalidOperationException("WhatsApp Cloud API configuration is incomplete.");if(!string.Equals(_settings.WhatsApp.OwnerUserId,userId,StringComparison.Ordinal))throw new CandidateAccessDeniedException();
        var phoneId=_settings.WhatsApp.PhoneNumberId!;var verified=await _whatsApp.VerifyAccountAsync(_settings.WhatsApp.AccessToken!,phoneId,ct);var account=await _db.ConnectedAccounts.SingleOrDefaultAsync(x=>x.UserId==userId&&x.Provider==MessageProvider.WhatsApp&&x.ProviderAccountId==phoneId,ct);
        if(account is null){account=new ConnectedAccount{UserId=userId,Provider=MessageProvider.WhatsApp,ProviderAccountId=phoneId};_db.ConnectedAccounts.Add(account);}
        account.Address=verified.DisplayNumber;account.DisplayName=verified.DisplayName;account.State=ConnectedAccountState.Connected;account.Scopes="whatsapp_business_messaging";account.EncryptedAccessToken=_protector.Protect(_settings.WhatsApp.AccessToken!);account.DisconnectedAtUtc=null;account.LastErrorCode=null;account.LastErrorSummary=null;await _db.SaveChangesAsync(ct);
        return new(account.Id,account.Provider,account.State,account.DisplayName,account.Address,account.Scopes.Split(' ',StringSplitOptions.RemoveEmptyEntries),account.LastSyncedAtUtc,account.LastErrorSummary);
    }
    public async Task<ConnectUrlDto> BeginGmailConnectAsync(string userId, CancellationToken ct)
    {
        EnsureGmailConfigured(); var state = InboxCrypto.RandomUrlToken(); var verifier = InboxCrypto.RandomUrlToken(48); var challenge = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(verifier))); var expires = DateTime.UtcNow.AddMinutes(10);
        _db.GmailOAuthStates.Add(new GmailOAuthState { StateHash = InboxCrypto.Sha256(state), UserId = userId, CodeVerifier = _protector.Protect(verifier), ExpiresAtUtc = expires }); await _db.SaveChangesAsync(ct);
        return new(_gmail.CreateAuthorizationUrl(state, challenge), expires);
    }
    public async Task CompleteGmailConnectAsync(string code, string state, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state)) throw new ArgumentException("OAuth code and state are required.");
        var hash = InboxCrypto.Sha256(state); var now = DateTime.UtcNow;
        var claimed = await _db.GmailOAuthStates.Where(x => x.StateHash == hash && x.ConsumedAtUtc == null && x.ExpiresAtUtc > now).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ConsumedAtUtc, (DateTime?)now), ct);
        if (claimed != 1) throw new InvalidCredentialsException();
        var pending = await _db.GmailOAuthStates.SingleAsync(x => x.StateHash == hash, ct);
        var tokens = await _gmail.ExchangeCodeAsync(code, _protector.Unprotect(pending.CodeVerifier), ct); if (string.IsNullOrWhiteSpace(tokens.RefreshToken)) throw new InvalidCredentialsException();
        var profile = await _gmail.GetProfileAsync(tokens.AccessToken, ct);
        var account = await _db.ConnectedAccounts.SingleOrDefaultAsync(x => x.UserId == pending.UserId && x.Provider == MessageProvider.Gmail && x.ProviderAccountId == profile.Email && x.DisconnectedAtUtc == null, ct);
        if (account is null) { account = new ConnectedAccount { UserId = pending.UserId, Provider = MessageProvider.Gmail, ProviderAccountId = profile.Email, Address = profile.Email }; _db.ConnectedAccounts.Add(account); }
        account.DisplayName = profile.Email; account.Address = profile.Email; account.State = ConnectedAccountState.Connected; account.EncryptedAccessToken = _protector.Protect(tokens.AccessToken); account.EncryptedRefreshToken = _protector.Protect(tokens.RefreshToken); account.AccessTokenExpiresAtUtc = tokens.ExpiresAtUtc; account.Scopes = tokens.Scope ?? $"{GmailApiClient.ReadModifyScope} {GmailApiClient.SendScope}"; account.LastErrorCode = null; account.LastErrorSummary = null; account.DisconnectedAtUtc = null;
        await _db.SaveChangesAsync(ct);
    }
    public async Task DisconnectAsync(string userId, int accountId, CancellationToken ct)
    {
        var account = await OwnedAccountAsync(userId, accountId, ct); if (account.Provider == MessageProvider.Gmail && account.EncryptedRefreshToken is not null) { try { await _gmail.RevokeAsync(_protector.Unprotect(account.EncryptedRefreshToken), ct); } catch (GmailApiException ex) { _logger.LogWarning("Gmail token revoke failed with provider status {StatusCode}.", (int)ex.StatusCode); } }
        account.State = ConnectedAccountState.Revoked; account.DisconnectedAtUtc = DateTime.UtcNow; account.EncryptedAccessToken = null; account.EncryptedRefreshToken = null; await _db.SaveChangesAsync(ct);
    }
    public async Task SyncAsync(string userId, int accountId, CancellationToken ct) { var account = await OwnedAccountAsync(userId, accountId, ct); if (account.Provider != MessageProvider.Gmail) throw new InvalidOperationException("Manual synchronization is not available for this provider."); if(!_syncQueue.TryEnqueue(new InboxSyncRequest(userId,accountId)))throw new InvalidOperationException("A synchronization is already queued for this account or the queue is full."); }
    public async Task SyncAccountAsync(string userId,int accountId,CancellationToken ct){var account=await OwnedAccountAsync(userId,accountId,ct);if(account.Provider!=MessageProvider.Gmail)throw new InvalidOperationException("Synchronization is unavailable for this provider.");await SyncGmailAsync(account,ct);await PurgeExpiredMessagesAsync(ct);}
    public async Task SyncConnectedAccountsAsync(CancellationToken ct)
    {
        if (!await _syncGate.WaitAsync(0, ct)) return;
        try
        {
            var ids=await _db.ConnectedAccounts.Where(x=>x.Provider==MessageProvider.Gmail&&x.State==ConnectedAccountState.Connected&&x.DisconnectedAtUtc==null).Select(x=>x.Id).ToArrayAsync(ct);
            foreach(var id in ids){ct.ThrowIfCancellationRequested();var complete=false;for(var attempt=0;attempt<3&&!complete;attempt++){var account=await _db.ConnectedAccounts.FindAsync([id],ct);if(account is null)break;try{await SyncGmailAsync(account,ct);complete=true;}catch(GmailApiException ex) when(attempt<2&&(ex.StatusCode==System.Net.HttpStatusCode.TooManyRequests||(int)ex.StatusCode>=500)){await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2,attempt+1)),ct);}catch(HttpRequestException) when(attempt<2){await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2,attempt+1)),ct);}catch(Exception ex) when(ex is not OperationCanceledException){_logger.LogWarning("Inbox sync failed for account {AccountId} with error type {ErrorType}.",id,ex.GetType().Name);break;}}}
            await PurgeExpiredMessagesAsync(ct);
        }
        finally { _syncGate.Release(); }
    }
    private async Task PurgeExpiredMessagesAsync(CancellationToken ct)
    {
        if(_settings.RetentionDays<=0)return;var cutoff=DateTime.UtcNow.AddDays(-Math.Clamp(_settings.RetentionDays,1,3650));var expired=_db.UnifiedMessages.Where(x=>x.ReceivedAtUtc<cutoff).Select(x=>x.Id);
        await _db.MessageAttachments.Where(x=>expired.Contains(x.UnifiedMessageId)).ExecuteDeleteAsync(ct);
        await _db.MessageAIAnalyses.Where(x=>expired.Contains(x.UnifiedMessageId)).ExecuteDeleteAsync(ct);
        await _db.MessageDeliveryStatuses.Where(x=>expired.Contains(x.UnifiedMessageId)).ExecuteDeleteAsync(ct);
        await _db.UnifiedMessages.Where(x=>x.ReceivedAtUtc<cutoff).ExecuteDeleteAsync(ct);
    }
    private async Task SyncGmailAsync(ConnectedAccount account, CancellationToken ct)
    {
        if (account.State == ConnectedAccountState.Syncing) throw new InvalidOperationException("This account is already synchronizing.");
        account.State = ConnectedAccountState.Syncing; account.LastErrorCode = null; account.LastErrorSummary = null; await _db.SaveChangesAsync(ct);
        try
        {
            var tokens = await GetValidAccessTokenAsync(account, ct); var checkpoint = await _db.MessageSyncCheckpoints.SingleOrDefaultAsync(x => x.ConnectedAccountId == account.Id, ct); checkpoint ??= new MessageSyncCheckpoint { ConnectedAccountId = account.Id, Provider = MessageProvider.Gmail };
            var page = await _gmail.SyncAsync(tokens, checkpoint.Cursor, ct); var parser = new NaukriEmailParser(_settings.NaukriVerifiedSenderDomains);
            foreach (var source in page.Messages)
            {
                if (await _db.UnifiedMessages.AnyAsync(x => x.ConnectedAccountId == account.Id && x.ProviderMessageId == source.Id, ct)) continue;
                var naukri = parser.Parse(source.SenderAddress, source.Subject, source.BodyText); var messageProvider = naukri.IsNaukri ? MessageProvider.NaukriEmail : MessageProvider.Gmail;
                if (!naukri.IsNaukri && !IsRecruitmentMessage(source)) continue;
                var conversation = await _db.Conversations.Include(x => x.Messages).SingleOrDefaultAsync(x => x.ConnectedAccountId == account.Id && x.ProviderConversationId == source.ThreadId, ct);
                var senderIsOwner = string.Equals(source.SenderAddress.Trim(),account.Address.Trim(),StringComparison.OrdinalIgnoreCase);
                var message = new UnifiedMessage { UserId = account.UserId, ConnectedAccountId = account.Id, Provider = messageProvider, ProviderMessageId = source.Id, ProviderThreadId = source.ThreadId, InternetMessageId=source.InternetMessageId, SenderName = source.SenderName, SenderAddress = source.SenderAddress, Recipient = source.Recipient, Subject = source.Subject, BodyText = source.BodyText, ReceivedAtUtc = source.ReceivedAtUtc, Direction = senderIsOwner ? MessageDirection.Outgoing : MessageDirection.Incoming, IsRead = source.IsRead, IsStarred = source.IsStarred, Category = naukri.IsNaukri ? naukri.Category : MessageCategory.General };
                if (conversation is null) { conversation = new Conversation { UserId = account.UserId, ConnectedAccountId = account.Id, Provider = messageProvider, ProviderConversationId = source.ThreadId, ProviderThreadId = source.ThreadId, Subject = source.Subject, RecruiterName = senderIsOwner ? source.Recipient : source.SenderName, RecruiterAddress = senderIsOwner ? source.Recipient : source.SenderAddress, State = senderIsOwner ? ConversationState.WaitingForRecruiter : ConversationState.WaitingForCandidate, LastMessageAtUtc = source.ReceivedAtUtc }; _db.Conversations.Add(conversation); }
                else { conversation.LastMessageAtUtc = source.ReceivedAtUtc > conversation.LastMessageAtUtc ? source.ReceivedAtUtc : conversation.LastMessageAtUtc; if (senderIsOwner) conversation.State = ConversationState.WaitingForRecruiter; else conversation.State = ConversationState.WaitingForCandidate; }
                message.Conversation = conversation; message.CompanyId = (await _companyResolver.ResolveAsync(conversation.CompanyId,source.SenderAddress,naukri.CompanyName,source.Subject+" "+source.BodyText,ct))?.Id;
                if (conversation.CompanyId is null) conversation.CompanyId=message.CompanyId;
                if(conversation.JobApplicationId.HasValue){message.JobApplicationId=conversation.JobApplicationId;message.JobId=conversation.JobId;message.CompanyId=conversation.CompanyId;}else{var match=await _applicationMatcher.MatchAsync(account.UserId,message.CompanyId,source.SenderAddress,source.Subject,source.BodyText,ct);if(match is not null){conversation.JobApplicationId=match.JobApplicationId;conversation.JobId=match.JobId;conversation.CompanyId=match.CompanyId;message.JobApplicationId=match.JobApplicationId;message.JobId=match.JobId;message.CompanyId=match.CompanyId;}}
                foreach (var a in source.Attachments.Where(x => x.SizeBytes >= 0 && x.SizeBytes <= _settings.MaxAttachmentSize)) message.Attachments.Add(new MessageAttachment { UserId = account.UserId, ProviderAttachmentId = a.Id, FileName = Path.GetFileName(a.FileName), ContentType = a.ContentType, SizeBytes = a.SizeBytes, IsAvailableForDownload = messageProvider == MessageProvider.Gmail });
                _db.UnifiedMessages.Add(message);
            }
            checkpoint.Cursor = page.HistoryId; checkpoint.LastAttemptAtUtc = DateTime.UtcNow; checkpoint.LastSuccessfulSyncAtUtc = DateTime.UtcNow; if (_db.Entry(checkpoint).State == EntityState.Detached) _db.MessageSyncCheckpoints.Add(checkpoint);
            account.LastSyncedAtUtc = DateTime.UtcNow; account.State = ConnectedAccountState.Connected; await _db.SaveChangesAsync(ct);
        }
        catch (GmailApiException ex)
        {
            account.State = ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden ? ConnectedAccountState.Expired : ConnectedAccountState.Error; account.LastErrorCode = ((int)ex.StatusCode).ToString(); account.LastErrorSummary = ex.Message; account.UpdatedAt = DateTime.UtcNow; await _db.SaveChangesAsync(ct); throw;
        }
        catch { account.State = ConnectedAccountState.Error; account.LastErrorCode = "SYNC_FAILED"; account.LastErrorSummary = "Inbox synchronization failed."; await _db.SaveChangesAsync(CancellationToken.None); throw; }
    }
    public async Task<PagedResult<InboxItemDto>> ListAsync(string userId, InboxQueryDto query, CancellationToken ct)
    {
        var page = Math.Max(query.PageNumber, 1); var size = Math.Clamp(query.PageSize, 1, 100);
        var q = _db.UnifiedMessages.AsNoTracking().Where(x => x.UserId == userId && (query.IncludeArchived || !x.IsArchived));
        if (query.Provider.HasValue) q = q.Where(x => x.Provider == query.Provider.Value); if (query.Category.HasValue) q = q.Where(x => x.Category == query.Category.Value); if (query.UnreadOnly == true) q = q.Where(x => !x.IsRead); if (query.StarredOnly == true) q = q.Where(x => x.IsStarred);
        if (!string.IsNullOrWhiteSpace(query.Search)) { var term = query.Search.Trim(); q = q.Where(x => x.Subject.Contains(term) || x.BodyText.Contains(term) || x.SenderName.Contains(term) || x.SenderAddress.Contains(term)); }
        if (query.FollowUpOnly) q = q.Where(x => _db.MessageFollowUps.Any(f => f.UserId == userId && f.ConversationId == x.ConversationId && (f.State == FollowUpState.Pending || f.State == FollowUpState.Snoozed)));
        var count = await q.CountAsync(ct); q = query.Sort.Equals("oldest", StringComparison.OrdinalIgnoreCase) ? q.OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.Id) : q.OrderByDescending(x => x.ReceivedAtUtc).ThenByDescending(x => x.Id);
        var entities = await q.Skip((int)Math.Min((long)(page - 1) * size, int.MaxValue)).Take(size).Include(x => x.Company).Include(x => x.Job).Include(x => x.Conversation).ToListAsync(ct);
        var ids = entities.Select(x => x.ConversationId).ToArray(); var pending = await _db.MessageFollowUps.Where(x => x.UserId == userId && ids.Contains(x.ConversationId) && (x.State == FollowUpState.Pending || x.State == FollowUpState.Snoozed)).Select(x => x.ConversationId).Distinct().ToListAsync(ct);
        var items = entities.Select(x => new InboxItemDto(x.Id,x.ConversationId,x.Provider,x.SenderName,x.SenderAddress,x.Recipient,x.Subject,Preview(x.BodyText),x.ReceivedAtUtc,x.Direction,x.IsRead,x.IsStarred,x.IsArchived,x.Category,x.CompanyId,x.Company?.Name,x.JobId,x.Job?.JobTitle,x.JobApplicationId,x.Conversation?.RecruiterName,pending.Contains(x.ConversationId))).ToArray();
        return new PagedResult<InboxItemDto> { Items = items, PageNumber = page, PageSize = size, TotalRecords = count, TotalPages = (int)Math.Ceiling(count / (double)size) };
    }
    public async Task<PagedResult<ConversationDto>> ListConversationsAsync(string userId, InboxQueryDto query, CancellationToken ct)
    {
        var page = Math.Max(query.PageNumber,1); var size = Math.Clamp(query.PageSize,1,100); var q = _db.Conversations.AsNoTracking().Where(x => x.UserId == userId);
        if (query.Provider.HasValue) q = q.Where(x => x.Provider == query.Provider.Value); if (!query.IncludeArchived) q = q.Where(x => x.State != ConversationState.Archived);
        if (query.Category.HasValue) q = q.Where(x => x.Messages.Any(m => m.Category == query.Category.Value)); if (query.UnreadOnly == true) q = q.Where(x => x.Messages.Any(m => !m.IsRead)); if (query.FollowUpOnly) q = q.Where(x => x.FollowUps.Any(f => f.State == FollowUpState.Pending || f.State == FollowUpState.Snoozed));
        if (!string.IsNullOrWhiteSpace(query.Search)) { var s=query.Search.Trim(); q=q.Where(x=>x.Subject.Contains(s)||x.RecruiterName.Contains(s)||x.RecruiterAddress.Contains(s)); }
        var count=await q.CountAsync(ct); var entities=await q.OrderByDescending(x=>x.LastMessageAtUtc).Skip((int)Math.Min((long)(page-1)*size,int.MaxValue)).Take(size).Include(x=>x.Company).Include(x=>x.Job).Include(x=>x.JobApplication).Include(x=>x.Messages).ThenInclude(x=>x.Attachments).Include(x=>x.FollowUps).ToListAsync(ct);
        return new PagedResult<ConversationDto>{Items=entities.Select(MapConversation).ToArray(),PageNumber=page,PageSize=size,TotalRecords=count,TotalPages=(int)Math.Ceiling(count/(double)size)};
    }
    public async Task<ConversationDto?> GetConversationAsync(string userId, int conversationId, CancellationToken ct)
    { var item=await _db.Conversations.AsNoTracking().Where(x=>x.UserId==userId&&x.Id==conversationId).Include(x=>x.Company).Include(x=>x.Job).Include(x=>x.JobApplication).Include(x=>x.Messages).ThenInclude(x=>x.Attachments).Include(x=>x.FollowUps).SingleOrDefaultAsync(ct); return item is null?null:MapConversation(item); }
    public async Task<MessageDto?> GetMessageAsync(string userId, int messageId, CancellationToken ct)
    { var x=await _db.UnifiedMessages.AsNoTracking().Where(m=>m.UserId==userId&&m.Id==messageId).Include(m=>m.Attachments).SingleOrDefaultAsync(ct); return x is null?null:MapMessage(x); }
    public async Task<InboxAttachmentDownload?> DownloadAttachmentAsync(string userId,int messageId,int attachmentId,CancellationToken ct)
    {
        var a=await _db.MessageAttachments.Include(x=>x.Message).SingleOrDefaultAsync(x=>x.Id==attachmentId&&x.UserId==userId&&x.UnifiedMessageId==messageId,ct);if(a is null||!a.IsAvailableForDownload||a.Message is null)return null;
        if(a.Message.Provider==MessageProvider.Gmail){var bytes=await WithGmailTokenResult(a.Message.ConnectedAccountId,(account,token)=>_gmail.GetAttachmentAsync(token,a.Message.ProviderMessageId,a.ProviderAttachmentId,_settings.MaxAttachmentSize,ct),ct);return new InboxAttachmentDownload(Path.GetFileName(a.FileName),"application/octet-stream",bytes);}
        if(a.Message.Provider==MessageProvider.WhatsApp){var account=await OwnedAccountAsync(userId,a.Message.ConnectedAccountId,ct);if(account.Provider!=MessageProvider.WhatsApp||string.IsNullOrWhiteSpace(account.EncryptedAccessToken))return null;var media=await _whatsApp.DownloadMediaAsync(_protector.Unprotect(account.EncryptedAccessToken),a.ProviderAttachmentId,_settings.MaxAttachmentSize,ct);return new InboxAttachmentDownload(Path.GetFileName(a.FileName),"application/octet-stream",media.Bytes);}
        return null;
    }
    public async Task SetMessageFlagAsync(string userId, int messageId, string flag, bool value, CancellationToken ct)
    {
        var x=await _db.UnifiedMessages.SingleOrDefaultAsync(m=>m.UserId==userId&&m.Id==messageId,ct)??throw new KeyNotFoundException("Message was not found.");
        if (flag=="read"&&x.Provider==MessageProvider.Gmail) await WithGmailToken(x.ConnectedAccountId,(account,token)=>_gmail.SetReadAsync(token,x.ProviderMessageId,value,ct),ct);
        if (flag=="star"&&x.Provider==MessageProvider.Gmail) await WithGmailToken(x.ConnectedAccountId,(account,token)=>_gmail.SetStarredAsync(token,x.ProviderMessageId,value,ct),ct);
        if (flag=="archive"&&x.Provider==MessageProvider.Gmail) await WithGmailToken(x.ConnectedAccountId,(account,token)=>_gmail.SetArchivedAsync(token,x.ProviderMessageId,value,ct),ct);
        switch(flag){case "read":x.IsRead=value;break;case "star":x.IsStarred=value;break;case "archive":x.IsArchived=value;break;default:throw new ArgumentException("Unknown message flag.");} await _db.SaveChangesAsync(ct);
    }
    public async Task<ConversationDto> ReplyAsync(string userId, int conversationId, string body, CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(body)||body.Length>10000)throw new ArgumentException("Reply must contain 1 to 10,000 characters.");
        var c=await _db.Conversations.Include(x=>x.Messages).SingleOrDefaultAsync(x=>x.UserId==userId&&x.Id==conversationId,ct)??throw new KeyNotFoundException("Conversation was not found.");
        if(c.Provider is not (MessageProvider.Gmail or MessageProvider.NaukriEmail or MessageProvider.WhatsApp))throw new InvalidOperationException("Reply is unavailable for this provider or account.");
        var account=await OwnedAccountAsync(userId,c.ConnectedAccountId,ct); var address=account.Address; var recipient=c.RecruiterAddress;
        string providerMessageId;
        if(c.Provider==MessageProvider.WhatsApp){var latestInbound=await _db.UnifiedMessages.Where(x=>x.ConversationId==c.Id&&x.Direction==MessageDirection.Incoming).MaxAsync(x=>(DateTime?)x.ReceivedAtUtc,ct);if(!latestInbound.HasValue||DateTime.UtcNow-latestInbound.Value>TimeSpan.FromHours(24))throw new InvalidOperationException("A WhatsApp free-form reply is allowed only within the 24-hour customer-service window; an approved template is required outside it.");providerMessageId=await _whatsApp.SendTextAsync(_protector.Unprotect(account.EncryptedAccessToken??throw new InvalidOperationException("WhatsApp account is disconnected.")),account.ProviderAccountId,recipient,body,ct);}
        else{var inReplyTo=c.Messages.Where(x=>x.Direction==MessageDirection.Incoming).OrderByDescending(x=>x.ReceivedAtUtc).Select(x=>x.InternetMessageId).FirstOrDefault();providerMessageId=await SendGmailAsync(account.Id,c.ProviderThreadId??c.ProviderConversationId,recipient,c.Subject,body,inReplyTo,ct);}
        var sent=new UnifiedMessage{UserId=userId,ConversationId=c.Id,ConnectedAccountId=account.Id,Provider=c.Provider,ProviderMessageId=providerMessageId,ProviderThreadId=c.ProviderThreadId,SenderName=address,SenderAddress=address,Recipient=recipient,Subject=c.Subject,BodyText=body,ReceivedAtUtc=DateTime.UtcNow,Direction=MessageDirection.Outgoing,IsRead=true,Category=MessageCategory.General};
        c.State=ConversationState.WaitingForRecruiter;c.LastMessageAtUtc=sent.ReceivedAtUtc;_db.UnifiedMessages.Add(sent);if(c.Provider==MessageProvider.WhatsApp)sent.DeliveryStatuses.Add(new MessageDeliveryStatus{Provider=MessageProvider.WhatsApp,Status="sent",StatusAtUtc=sent.ReceivedAtUtc});await _db.SaveChangesAsync(ct);return (await GetConversationAsync(userId,c.Id,ct))!;
    }
    public async Task AssociateApplicationAsync(string userId,int conversationId,int? applicationId,CancellationToken ct)
    {
        var c=await _db.Conversations.SingleOrDefaultAsync(x=>x.UserId==userId&&x.Id==conversationId,ct)??throw new KeyNotFoundException("Conversation was not found.");
        if(applicationId.HasValue){var app=await _db.JobApplications.Include(x=>x.CandidateProfile).Include(x=>x.Job).SingleOrDefaultAsync(x=>x.Id==applicationId&&x.CandidateProfile.UserId==userId,ct)??throw new KeyNotFoundException("Application was not found.");c.JobApplicationId=app.Id;c.JobId=app.JobId;c.CompanyId=app.Job.CompanyId; foreach(var m in await _db.UnifiedMessages.Where(x=>x.ConversationId==c.Id).ToListAsync(ct)){m.JobApplicationId=app.Id;m.JobId=app.JobId;m.CompanyId=app.Job.CompanyId;} }
        else {c.JobApplicationId=null;foreach(var m in await _db.UnifiedMessages.Where(x=>x.ConversationId==c.Id).ToListAsync(ct))m.JobApplicationId=null;}
        await _db.SaveChangesAsync(ct);
    }
    public async Task AssociateCompanyAsync(string userId,int conversationId,int? companyId,CancellationToken ct)
    {
        var conversation=await _db.Conversations.SingleOrDefaultAsync(x=>x.Id==conversationId&&x.UserId==userId,ct)??throw new KeyNotFoundException("Conversation was not found.");if(companyId.HasValue&&!await _db.Companies.AnyAsync(x=>x.Id==companyId.Value&&x.IsActive,ct))throw new KeyNotFoundException("Company was not found.");conversation.CompanyId=companyId;foreach(var message in await _db.UnifiedMessages.Where(x=>x.UserId==userId&&x.ConversationId==conversationId).ToListAsync(ct))message.CompanyId=companyId;await _db.SaveChangesAsync(ct);
    }
    public async Task<MessageAnalysisDto> AnalyzeAsync(string userId,int messageId,CancellationToken ct)
    {
        var m=await _db.UnifiedMessages.SingleOrDefaultAsync(x=>x.UserId==userId&&x.Id==messageId,ct)??throw new KeyNotFoundException("Message was not found.");
        var response=await _ai.ExecuteAsync(new(){Operation="message-classification",Content=m.BodyText[..Math.Min(m.BodyText.Length,12000)],Context=$"Subject: {m.Subject}\nSender: {m.SenderName} <{m.SenderAddress}>. Return JSON with category, confidence, summary, importantDates, followUpRecommendation. Do not infer unsupported details."},ct);
        var analysis=ParseAnalysis(response.Result,m.Id,response.IsMock);var row=await _db.MessageAIAnalyses.SingleOrDefaultAsync(x=>x.UnifiedMessageId==m.Id,ct); if(row is null){row=new MessageAIAnalysis{UserId=userId,UnifiedMessageId=m.Id};_db.MessageAIAnalyses.Add(row);} row.Category=analysis.Category;row.Confidence=analysis.Confidence;row.Summary=analysis.Summary;row.ImportantDatesJson=JsonSerializer.Serialize(analysis.ImportantDates);row.FollowUpRecommendation=analysis.FollowUpRecommendation;row.IsMock=analysis.IsMock; m.Category=analysis.Category;await _db.SaveChangesAsync(ct);return analysis;
    }
    public async Task<string> SuggestReplyAsync(string userId,int messageId,CancellationToken ct)
    {var m=await _db.UnifiedMessages.SingleOrDefaultAsync(x=>x.UserId==userId&&x.Id==messageId,ct)??throw new KeyNotFoundException("Message was not found.");var r=await _ai.ExecuteAsync(new(){Operation="suggest-reply",Content=m.BodyText[..Math.Min(m.BodyText.Length,10000)],Context=$"Subject: {m.Subject}. Draft a concise response using only supplied facts. Never make commitments or invent dates, salary, or job details."},ct);var analysis=await _db.MessageAIAnalyses.SingleOrDefaultAsync(x=>x.UnifiedMessageId==m.Id,ct);if(analysis is null){analysis=new MessageAIAnalysis{UserId=userId,UnifiedMessageId=m.Id,Category=m.Category,Confidence=0,Summary=""};_db.MessageAIAnalyses.Add(analysis);}analysis.SuggestedReply=r.Result[..Math.Min(r.Result.Length,10000)];analysis.IsMock=r.IsMock;await _db.SaveChangesAsync(ct);return r.Result;}
    public async Task<string> SummarizeAsync(string userId,int conversationId,CancellationToken ct)
    {var c=await _db.Conversations.AsNoTracking().Where(x=>x.UserId==userId&&x.Id==conversationId).Include(x=>x.Messages.OrderBy(m=>m.ReceivedAtUtc)).SingleOrDefaultAsync(ct)??throw new KeyNotFoundException("Conversation was not found.");var body=string.Join("\n---\n",c.Messages.TakeLast(20).Select(x=>$"{x.ReceivedAtUtc:O} {x.Direction} {x.SenderName}: {x.BodyText[..Math.Min(x.BodyText.Length,4000)]}"));return (await _ai.ExecuteAsync(new(){Operation="conversation-summary",Content=body,Context="Summarize only facts stated in messages. Clearly flag unknown details."},ct)).Result;}

    private async Task<string> GetValidAccessTokenAsync(ConnectedAccount a,CancellationToken ct)
    {
        var gate=TokenRefreshLocks.GetOrAdd(a.Id,_=>new SemaphoreSlim(1,1));await gate.WaitAsync(ct);
        try
        {
            await _db.Entry(a).ReloadAsync(ct);
            if(a.DisconnectedAtUtc is not null||a.EncryptedAccessToken is null||a.EncryptedRefreshToken is null)throw new InvalidOperationException("Connected Gmail credentials are unavailable.");
            if(a.AccessTokenExpiresAtUtc>DateTime.UtcNow.AddMinutes(2))return _protector.Unprotect(a.EncryptedAccessToken);
            try
            {
                var refreshed=await _gmail.RefreshAsync(_protector.Unprotect(a.EncryptedRefreshToken),ct);a.EncryptedAccessToken=_protector.Protect(refreshed.AccessToken);if(refreshed.RefreshToken is not null)a.EncryptedRefreshToken=_protector.Protect(refreshed.RefreshToken);a.AccessTokenExpiresAtUtc=refreshed.ExpiresAtUtc;await _db.SaveChangesAsync(ct);return refreshed.AccessToken;
            }
            catch(GmailApiException ex) when(ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
            {
                await _db.Entry(a).ReloadAsync(ct);
                if(a.DisconnectedAtUtc is null&&a.AccessTokenExpiresAtUtc>DateTime.UtcNow.AddMinutes(2)&&a.EncryptedAccessToken is not null)return _protector.Unprotect(a.EncryptedAccessToken);
                a.State=ConnectedAccountState.Expired;a.LastErrorCode="TOKEN_EXPIRED";a.LastErrorSummary="Provider authorization expired or was revoked.";await _db.SaveChangesAsync(ct);throw;
            }
            catch(DbUpdateConcurrencyException)
            {
                await _db.Entry(a).ReloadAsync(ct);
                if(a.DisconnectedAtUtc is null&&a.AccessTokenExpiresAtUtc>DateTime.UtcNow.AddMinutes(2)&&a.EncryptedAccessToken is not null)return _protector.Unprotect(a.EncryptedAccessToken);
                throw;
            }
        }
        finally{gate.Release();}
    }
    private async Task WithGmailToken(int accountId,Func<ConnectedAccount,string,Task> action,CancellationToken ct){var a=await _db.ConnectedAccounts.SingleAsync(x=>x.Id==accountId,ct);try{await action(a,await GetValidAccessTokenAsync(a,ct));}catch(GmailApiException ex){if(ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden){a.State=ConnectedAccountState.Expired;a.LastErrorCode="AUTH_REVOKED";a.LastErrorSummary="Provider authorization expired or was revoked.";await _db.SaveChangesAsync(ct);}throw;}}
    private async Task<string> SendGmailAsync(int accountId,string threadId,string recipient,string subject,string body,string? inReplyTo,CancellationToken ct){var a=await _db.ConnectedAccounts.SingleAsync(x=>x.Id==accountId,ct);try{return await _gmail.SendReplyAsync(await GetValidAccessTokenAsync(a,ct),threadId,recipient,subject,body,inReplyTo,ct);}catch(GmailApiException ex){if(ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden){a.State=ConnectedAccountState.Expired;a.LastErrorCode="AUTH_REVOKED";a.LastErrorSummary="Provider authorization expired or was revoked.";await _db.SaveChangesAsync(ct);}throw;}}
    private async Task<T> WithGmailTokenResult<T>(int accountId,Func<ConnectedAccount,string,Task<T>> action,CancellationToken ct){var a=await _db.ConnectedAccounts.SingleAsync(x=>x.Id==accountId,ct);return await action(a,await GetValidAccessTokenAsync(a,ct));}
    private async Task<ConnectedAccount> OwnedAccountAsync(string userId,int id,CancellationToken ct)=>await _db.ConnectedAccounts.SingleOrDefaultAsync(x=>x.Id==id&&x.UserId==userId&&x.DisconnectedAtUtc==null,ct)??throw new KeyNotFoundException("Connected account was not found.");
    private static bool IsRecruitmentMessage(GmailMessage x)=>System.Text.RegularExpressions.Regex.IsMatch(x.Subject+" "+x.BodyText,@"\b(recruit(?:er|ing|ment)?|interview|application|assessment|offer|hiring|job opportunity|candidate|resume|cv|position)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private bool WhatsAppConfigured=>!string.IsNullOrWhiteSpace(_settings.WhatsApp.BusinessAccountId)&&!string.IsNullOrWhiteSpace(_settings.WhatsApp.PhoneNumberId)&&!string.IsNullOrWhiteSpace(_settings.WhatsApp.AccessToken)&&!string.IsNullOrWhiteSpace(_settings.WhatsApp.VerifyToken)&&!string.IsNullOrWhiteSpace(_settings.WhatsApp.AppSecret)&&!string.IsNullOrWhiteSpace(_settings.WhatsApp.OwnerUserId);
    private void EnsureGmailConfigured(){if(!_gmail.IsConfigured||!_protector.IsConfigured)throw new InvalidOperationException("Gmail OAuth and inbox token encryption are not configured.");}
    private static string Preview(string value)=>value.Length<=180?value:value[..180];
    private static MessageDto MapMessage(UnifiedMessage x)=>new(x.Id,x.ConversationId,x.Provider,x.SenderName,x.SenderAddress,x.Recipient,x.Subject,x.BodyText,x.ReceivedAtUtc,x.Direction,x.IsRead,x.IsStarred,x.IsArchived,x.Category,x.Attachments.Select(a=>new AttachmentDto(a.Id,a.FileName,a.ContentType,a.SizeBytes,a.IsAvailableForDownload)).ToArray());
    private static ConversationDto MapConversation(Conversation x)=>new(x.Id,x.Provider,x.ProviderConversationId,x.ProviderThreadId,x.Subject,x.RecruiterName,x.RecruiterAddress,x.CompanyId,x.Company?.Name,x.Company is not null&&CompanyVerification.HasVerifiedLogo(x.Company)?x.Company.LogoUrl:null,x.JobId,x.Job?.JobTitle,x.JobApplicationId,x.JobApplication?.ApplicationStatus.ToString(),x.State,x.LastMessageAtUtc,x.Messages.OrderBy(m=>m.ReceivedAtUtc).Select(MapMessage).ToArray(),x.FollowUps.Where(f=>f.State is FollowUpState.Pending or FollowUpState.Snoozed).OrderBy(f=>f.RemindAtUtc).Select(f=>(DateTime?)f.RemindAtUtc).FirstOrDefault());
    private static MessageAnalysisDto ParseAnalysis(string text,int id,bool mock)
    {
        try { using var j=JsonDocument.Parse(text);var root=j.RootElement;var category=Enum.TryParse<MessageCategory>(root.TryGetProperty("category",out var cat)?cat.GetString():null,true,out var parsed)?parsed:MessageCategory.General;var conf=root.TryGetProperty("confidence",out var cf)&&cf.TryGetDecimal(out var c)?Math.Clamp(c,0,100):0;var summary=root.TryGetProperty("summary",out var su)?su.GetString()??"":string.Empty;var dates=root.TryGetProperty("importantDates",out var ds)&&ds.ValueKind==JsonValueKind.Array?ds.EnumerateArray().Select(x=>x.GetString()??"").Where(x=>x.Length>0).Take(20).ToArray():[];var follow=root.TryGetProperty("followUpRecommendation",out var fr)?fr.GetString():null;return new(id,category,conf,summary,dates,root.TryGetProperty("suggestedReply",out var sr)?sr.GetString():null,follow,mock); } catch(JsonException){return new(id,MessageCategory.General,0,text[..Math.Min(text.Length,4000)],[],null,null,mock);}
    }
}
