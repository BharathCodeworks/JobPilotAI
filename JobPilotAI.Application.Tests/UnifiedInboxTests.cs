using System.Net;
using System.Security.Cryptography;
using System.Text;
using JobPilotAI.Application.Configuration;
using JobPilotAI.Application.DTOs.Inbox;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;
using JobPilotAI.Infrastructure.Ai;
using JobPilotAI.Infrastructure.Inbox;
using JobPilotAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace JobPilotAI.Application.Tests;

public sealed class UnifiedInboxTests
{
    private static InboxSettings Settings => new() { EncryptionKey = Convert.ToBase64String(Enumerable.Range(0,32).Select(x=>(byte)x).ToArray()), Google = new GoogleSettings { ClientId = "client", ClientSecret = "secret", RedirectUri = "https://localhost/api/v1/integrations/gmail/callback" }, WhatsApp = new WhatsAppSettings { BusinessAccountId="business",PhoneNumberId="phone-id",AccessToken="private-token",VerifyToken="verify",AppSecret="app-secret",OwnerUserId="owner" } };
    private static JobPilotDbContext Context() => new(new DbContextOptionsBuilder<JobPilotDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public void NaukriParser_RequiresVerifiedSenderAndRecognizedContent()
    {
        var parser=new NaukriEmailParser(["naukri.com","naukri.co.in"]);
        var valid=parser.Parse("Recruiter <talent@naukri.com>","Interview invitation","Company: Acme Systems\nJob Title: Backend Engineer");
        Assert.True(valid.IsNaukri);Assert.Equal(MessageCategory.InterviewInvitation,valid.Category);Assert.Equal("Acme Systems",valid.CompanyName);Assert.Equal("Backend Engineer",valid.JobTitle);
        Assert.False(parser.Parse("attacker@example.com","Interview invitation","Naukri recruiter message").IsNaukri);
        Assert.False(parser.Parse("talent@naukri.com","Your account","Generic notice").IsNaukri);
        Assert.False(parser.Parse("not-an-email","Offer","Company: Acme").IsNaukri);
        Assert.True(parser.Parse("noreply@naukri.co.in","Application viewed","Your profile was viewed").IsNaukri);
        Assert.False(parser.Parse("noreply@naukri.com","Naukri","This notification has no known recruitment type").IsNaukri);
    }

    [Fact]
    public void WhatsAppWebhook_ValidatesHmacAndRejectsIncorrectSignature()
    {
        using var db=Context();var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));var processor=new WhatsAppWebhookProcessor(db,Options.Create(settings),protector,NullLogger<WhatsAppWebhookProcessor>.Instance);
        const string body="{\"entry\":[]}";var signature="sha256="+Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes("app-secret"),Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
        Assert.True(processor.VerifySignature(signature,body));Assert.False(processor.VerifySignature("sha256="+new string('0',64),body));Assert.False(processor.VerifySignature("",body));
    }

    [Fact]
    public void ProviderTokens_AreEncryptedAtRest()
    {
        var protector=new InboxTokenProtector(Options.Create(Settings));var encrypted=protector.Protect("oauth-refresh-secret");Assert.DoesNotContain("oauth-refresh-secret",encrypted);Assert.Equal("oauth-refresh-secret",protector.Unprotect(encrypted));
    }

    [Fact]
    public async Task WhatsAppConnect_ReportsConnectedOnlyAfterMetaVerification()
    {
        using var db=Context();var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));var handler=new FakeHandler(request=>{Assert.Equal(HttpMethod.Get,request.Method);Assert.Contains("/v27.0/phone-id?fields=",request.RequestUri!.ToString());Assert.Equal("Bearer",request.Headers.Authorization?.Scheme);return Json("{\"id\":\"phone-id\",\"verified_name\":\"Acme Recruiting\",\"display_phone_number\":\"+15550001111\"}");});var service=new UnifiedInboxService(db,new GmailApiClient(new HttpClient(new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.OK))),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient(handler),Options.Create(settings)),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);
        var connected=await service.ConnectWhatsAppAsync("owner",CancellationToken.None);Assert.Equal(ConnectedAccountState.Connected,connected.State);Assert.Equal("+15550001111",connected.Address);Assert.Equal("Acme Recruiting",connected.DisplayName);Assert.DoesNotContain("private-token",(await db.ConnectedAccounts.SingleAsync()).EncryptedAccessToken);
    }

    [Fact]
    public async Task WhatsAppConnect_DoesNotCreateConnectedAccountWhenMetaVerificationFails()
    {
        using var db=Context();var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));var service=new UnifiedInboxService(db,new GmailApiClient(new HttpClient(new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.OK))),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient(new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.Unauthorized))),Options.Create(settings)),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);
        await Assert.ThrowsAsync<WhatsAppApiException>(()=>service.ConnectWhatsAppAsync("owner",CancellationToken.None));Assert.Empty(await db.ConnectedAccounts.ToListAsync());
    }

    [Fact]
    public async Task WhatsAppMediaDownload_UsesTrustedHttpsHostAndEnforcesSizeLimit()
    {
        var calls=0;var api=new WhatsAppCloudApi(new HttpClient(new FakeHandler(request=>{calls++;if(request.RequestUri!.Host=="graph.facebook.com")return Json("{\"url\":\"https://lookaside.fbsbx.com/media/1\",\"mime_type\":\"application/pdf\",\"file_size\":4}");return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(Encoding.UTF8.GetBytes("test"))};})),Options.Create(Settings));var downloaded=await api.DownloadMediaAsync("token","media-id",4,CancellationToken.None);Assert.Equal("application/pdf",downloaded.ContentType);Assert.Equal(Encoding.UTF8.GetBytes("test"),downloaded.Bytes);Assert.Equal(2,calls);
        calls=0;var untrusted=new WhatsAppCloudApi(new HttpClient(new FakeHandler(_=>{calls++;return Json("{\"url\":\"https://evil.example/media/1\",\"mime_type\":\"application/pdf\",\"file_size\":4}");})),Options.Create(Settings));await Assert.ThrowsAsync<WhatsAppApiException>(()=>untrusted.DownloadMediaAsync("token","media-id",10,CancellationToken.None));Assert.Equal(1,calls);
    }

    [Fact]
    public void InboxSyncQueue_DeduplicatesPendingAccountWork()
    {
        var queue=new InboxSyncQueue();var request=new InboxSyncRequest("owner",7);Assert.True(queue.TryEnqueue(request));Assert.False(queue.TryEnqueue(request));queue.Complete(request);Assert.True(queue.TryEnqueue(request));
    }

    [Fact]
    public void LinkedInAdapter_ReportsMessagingUnavailableEvenWhenCredentialsAreConfigured()
    {
        var settings=Settings;settings=new InboxSettings{EncryptionKey=settings.EncryptionKey,Google=settings.Google,WhatsApp=settings.WhatsApp,LinkedIn=new LinkedInSettings{ClientId="configured",ClientSecret="configured",MessagingApproved=true,ApprovedScopes=["w_member_social"]}};var adapter=new LinkedInProviderAdapter(Options.Create(settings));var status=adapter.GetStatus();Assert.Equal(ConnectedAccountState.Unavailable,status.State);Assert.False(status.IsConfigured);Assert.Contains("no approved messaging API client",status.Capabilities.Single().Reason);
    }

    [Fact]
    public void ProviderStatus_DoesNotClaimOptionalProvidersAreConnectedWhenCredentialsAreAbsent()
    {
        using var db=Context();var settings=new InboxSettings();var protector=new InboxTokenProtector(Options.Create(settings));var service=new UnifiedInboxService(db,new GmailApiClient(new HttpClient(new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.OK))),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient()),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);
        var status=service.GetProviderStatuses().ToDictionary(x=>x.Provider);Assert.Equal(ConnectedAccountState.NotConfigured,status[MessageProvider.Gmail].State);Assert.Equal(ConnectedAccountState.NotConfigured,status[MessageProvider.WhatsApp].State);Assert.Equal(ConnectedAccountState.Unavailable,status[MessageProvider.LinkedIn].State);Assert.Equal(ConnectedAccountState.NotConfigured,status[MessageProvider.NaukriEmail].State);Assert.All(status.Values,x=>Assert.False(x.IsConfigured));
    }

    [Fact]
    public async Task AiAnalysis_IsStoredSeparatelyAndDoesNotChangeOriginalMessage()
    {
        using var db=Context();var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));var account=new ConnectedAccount{UserId="owner",Provider=MessageProvider.Gmail,ProviderAccountId="g",Address="g@example.com",State=ConnectedAccountState.Connected,EncryptedAccessToken=protector.Protect("a"),EncryptedRefreshToken=protector.Protect("r"),AccessTokenExpiresAtUtc=DateTime.UtcNow.AddHours(1)};db.ConnectedAccounts.Add(account);var conversation=new Conversation{UserId="owner",ConnectedAccount=account,Provider=MessageProvider.Gmail,ProviderConversationId="t",Subject="Interview",RecruiterAddress="hr@example.com"};db.Conversations.Add(conversation);var original="The interview is scheduled for next week.";var message=new UnifiedMessage{UserId="owner",ConnectedAccount=account,Conversation=conversation,Provider=MessageProvider.Gmail,ProviderMessageId="m",SenderName="HR",SenderAddress="hr@example.com",Recipient="g@example.com",Subject="Interview",BodyText=original,ReceivedAtUtc=DateTime.UtcNow};db.UnifiedMessages.Add(message);await db.SaveChangesAsync();
        var service=new UnifiedInboxService(db,new GmailApiClient(new HttpClient(new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.OK))),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient()),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);
        var analysis=await service.AnalyzeAsync("owner",message.Id,CancellationToken.None);Assert.True(analysis.IsMock);Assert.Equal(original,(await db.UnifiedMessages.SingleAsync()).BodyText);Assert.Single(await db.MessageAIAnalyses.ToListAsync());
    }

    [Fact]
    public async Task FollowUp_CanBeCreatedAndCompletedOnlyByOwner()
    {
        using var db=Context();var account=new ConnectedAccount{UserId="owner",Provider=MessageProvider.Gmail,ProviderAccountId="g",Address="g@example.com",State=ConnectedAccountState.Connected};db.ConnectedAccounts.Add(account);var conversation=new Conversation{UserId="owner",ConnectedAccount=account,Provider=MessageProvider.Gmail,ProviderConversationId="t",Subject="Interview",RecruiterAddress="hr@example.com"};db.Conversations.Add(conversation);await db.SaveChangesAsync();
        var service=new MessageFollowUpService(db,Options.Create(Settings));var created=await service.CreateAsync("owner",new FollowUpRequestDto(conversation.Id,null,"Send thank you","Follow up after interview",DateTime.UtcNow.AddDays(1)),CancellationToken.None);await Assert.ThrowsAsync<KeyNotFoundException>(()=>service.CompleteAsync("intruder",created.Id,CancellationToken.None));await service.CompleteAsync("owner",created.Id,CancellationToken.None);Assert.Equal(FollowUpState.Completed,(await db.MessageFollowUps.SingleAsync()).State);
    }

    [Fact]
    public async Task GmailExpiredRefreshToken_MarksAccountExpired()
    {
        using var db=Context();var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));var account=new ConnectedAccount{UserId="owner",Provider=MessageProvider.Gmail,ProviderAccountId="g",Address="g@example.com",State=ConnectedAccountState.Connected,EncryptedAccessToken=protector.Protect("old"),EncryptedRefreshToken=protector.Protect("refresh"),AccessTokenExpiresAtUtc=DateTime.UtcNow.AddMinutes(-1)};db.ConnectedAccounts.Add(account);await db.SaveChangesAsync();
        var handler=new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.Unauthorized));var service=new UnifiedInboxService(db,new GmailApiClient(new HttpClient(handler),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient()),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);
        await Assert.ThrowsAnyAsync<Exception>(()=>service.SyncAccountAsync("owner",account.Id,CancellationToken.None));Assert.Equal(ConnectedAccountState.Expired,(await db.ConnectedAccounts.SingleAsync()).State);
    }

    [Fact]
    public async Task GmailConcurrentRequests_RefreshAccountTokenOnlyOnce()
    {
        var root=new InMemoryDatabaseRoot();var options=new DbContextOptionsBuilder<JobPilotDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString(),root).Options;var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));int refreshCount=0;var handler=new FakeHandler(request=>{if(request.RequestUri!.Host=="oauth2.googleapis.com"){Interlocked.Increment(ref refreshCount);Thread.Sleep(50);return Json("{\"access_token\":\"fresh-access\",\"expires_in\":3600}");}return Json("{\"data\":\"ZmlsZQ\"}");});int accountId;int messageId;int attachmentId;
        await using(var seed=new JobPilotDbContext(options)){var account=new ConnectedAccount{UserId="owner",Provider=MessageProvider.Gmail,ProviderAccountId="g",Address="g@example.com",State=ConnectedAccountState.Connected,EncryptedAccessToken=protector.Protect("expired-access"),EncryptedRefreshToken=protector.Protect("refresh"),AccessTokenExpiresAtUtc=DateTime.UtcNow.AddMinutes(-1)};var conversation=new Conversation{UserId="owner",ConnectedAccount=account,Provider=MessageProvider.Gmail,ProviderConversationId="t",Subject="Resume",RecruiterAddress="hr@example.com"};var message=new UnifiedMessage{UserId="owner",ConnectedAccount=account,Conversation=conversation,Provider=MessageProvider.Gmail,ProviderMessageId="m",SenderAddress="hr@example.com",SenderName="HR",Recipient="g@example.com",Subject="Resume",BodyText="Please see attached",ReceivedAtUtc=DateTime.UtcNow};var attachment=new MessageAttachment{UserId="owner",Message=message,ProviderAttachmentId="a",FileName="resume.pdf",SizeBytes=4,IsAvailableForDownload=true};seed.Add(attachment);await seed.SaveChangesAsync();accountId=account.Id;messageId=message.Id;attachmentId=attachment.Id;}
        await using var db1=new JobPilotDbContext(options);await using var db2=new JobPilotDbContext(options);UnifiedInboxService Create(JobPilotDbContext db)=>new(db,new GmailApiClient(new HttpClient(handler),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient()),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);var first=Create(db1);var second=Create(db2);var results=await Task.WhenAll(first.DownloadAttachmentAsync("owner",messageId,attachmentId,CancellationToken.None),second.DownloadAttachmentAsync("owner",messageId,attachmentId,CancellationToken.None));Assert.All(results,x=>Assert.NotNull(x));Assert.Equal(1,refreshCount);Assert.Equal(ConnectedAccountState.Connected,(await db1.ConnectedAccounts.SingleAsync(x=>x.Id==accountId)).State);
    }

    [Fact]
    public async Task GmailReply_PropagatesProviderFailureWithoutLoggingContent()
    {
        var client=new GmailApiClient(new HttpClient(new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))),Options.Create(Settings));await Assert.ThrowsAsync<GmailApiException>(()=>client.SendReplyAsync("access","thread","hr@example.com","Interview","private body","<original@example.com>",CancellationToken.None));
    }

    [Fact]
    public async Task WhatsAppWebhook_DeduplicatesIncomingMessage()
    {
        using var db=Context();var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));db.ConnectedAccounts.Add(new ConnectedAccount{UserId="owner",Provider=MessageProvider.WhatsApp,ProviderAccountId="phone-id",Address="phone-id",DisplayName="WhatsApp Business",State=ConnectedAccountState.Connected,Scopes="whatsapp_business_messaging",EncryptedAccessToken=protector.Protect("private-token")});await db.SaveChangesAsync();var processor=new WhatsAppWebhookProcessor(db,Options.Create(settings),protector,NullLogger<WhatsAppWebhookProcessor>.Instance);
        const string body="{\"entry\":[{\"changes\":[{\"value\":{\"metadata\":{\"phone_number_id\":\"phone-id\"},\"messages\":[{\"id\":\"wamid.1\",\"from\":\"15551234567\",\"timestamp\":\"1735600000\",\"type\":\"text\",\"text\":{\"body\":\"Can we schedule an interview?\"}}]}}]}]}";
        await processor.ProcessAsync(body,CancellationToken.None);await processor.ProcessAsync(body,CancellationToken.None);
        Assert.Equal(1,await db.UnifiedMessages.CountAsync());Assert.Equal(1,await db.MessageWebhookEvents.CountAsync());Assert.Equal(MessageProvider.WhatsApp,(await db.UnifiedMessages.SingleAsync()).Provider);
        const string statusBody="{\"entry\":[{\"changes\":[{\"value\":{\"metadata\":{\"phone_number_id\":\"phone-id\"},\"statuses\":[{\"id\":\"wamid.1\",\"status\":\"read\",\"timestamp\":\"1735600100\"}]}}]}]}";
        await processor.ProcessAsync(statusBody,CancellationToken.None);await processor.ProcessAsync(statusBody,CancellationToken.None);Assert.Equal(1,await db.MessageDeliveryStatuses.CountAsync());Assert.Equal("read",(await db.MessageDeliveryStatuses.SingleAsync()).Status);
    }

    [Fact]
    public async Task GmailSync_MapsThreadAndAvoidsDuplicateImports()
    {
        var body=Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("Please interview for the Backend Engineer role."));
        var handler=new FakeHandler(request=>{
            var uri=request.RequestUri!.ToString();
            if(uri.Contains("/attachments/att-1"))return Json("{\"data\":\"ZmlsZS1ieXRlcw\"}");
            if(uri.Contains("/history?"))return Json("{\"historyId\":\"102\",\"history\":[]}");
            if(uri.Contains("/messages?"))return Json("{\"messages\":[{\"id\":\"gmail-message-1\"}]} ");
            if(uri.EndsWith("/profile"))return Json("{\"emailAddress\":\"candidate@example.com\",\"historyId\":\"101\"}");
            if(uri.Contains("messages/gmail-message-1?format=full"))return Json($"{{\"id\":\"gmail-message-1\",\"threadId\":\"thread-1\",\"internalDate\":\"1735600000000\",\"labelIds\":[\"UNREAD\"],\"payload\":{{\"mimeType\":\"multipart/mixed\",\"headers\":[{{\"name\":\"From\",\"value\":\"Recruiter <hr@example.org>\"}},{{\"name\":\"To\",\"value\":\"candidate@example.com\"}},{{\"name\":\"Subject\",\"value\":\"Interview invitation for Backend Engineer\"}},{{\"name\":\"Message-ID\",\"value\":\"<m1@example.org>\"}}],\"parts\":[{{\"mimeType\":\"text/plain\",\"body\":{{\"data\":\"{body}\"}}}},{{\"mimeType\":\"application/pdf\",\"filename\":\"details.pdf\",\"body\":{{\"attachmentId\":\"att-1\",\"size\":10}}}}]}}}}");
            return new HttpResponseMessage(HttpStatusCode.NotFound);});
        var settings=Settings;using var db=Context();var protector=new InboxTokenProtector(Options.Create(settings));var company=new Company{Name="Example Corp",NormalizedName="EXAMPLE CORP",Website="https://example.org",VerifiedDomain="example.org"};var candidate=new CandidateProfile{UserId="owner",FullName="Candidate",Email="candidate@example.com"};var job=new Job{JobTitle="Backend Engineer",CompanyName="Example Corp",Company=company,Location="Remote",JobDescription="Backend role",Source="Test",Status=JobStatus.Open,IsActive=true};db.Companies.Add(company);db.Jobs.Add(job);db.CandidateProfiles.Add(candidate);db.JobApplications.Add(new JobApplication{CandidateProfile=candidate,Job=job,ApplicationStatus=ApplicationStatus.Applied});var account=new ConnectedAccount{UserId="owner",Provider=MessageProvider.Gmail,ProviderAccountId="candidate@example.com",Address="candidate@example.com",DisplayName="Candidate",State=ConnectedAccountState.Connected,Scopes="gmail.modify gmail.send",EncryptedAccessToken=protector.Protect("access"),EncryptedRefreshToken=protector.Protect("refresh"),AccessTokenExpiresAtUtc=DateTime.UtcNow.AddHours(1)};db.ConnectedAccounts.Add(account);await db.SaveChangesAsync();
        var service=new UnifiedInboxService(db,new GmailApiClient(new HttpClient(handler),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient()),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);
        await service.SyncAccountAsync("owner",account.Id,CancellationToken.None);await service.SyncAccountAsync("owner",account.Id,CancellationToken.None);
        var message=await db.UnifiedMessages.Include(x=>x.Attachments).SingleAsync();var conversation=await db.Conversations.SingleAsync();Assert.Equal("thread-1",conversation.ProviderThreadId);Assert.Equal("<m1@example.org>",message.InternetMessageId);Assert.Contains("interview",message.BodyText);Assert.Equal(MessageDirection.Incoming,message.Direction);Assert.Equal(1,await db.UnifiedMessages.CountAsync());Assert.Equal((await db.JobApplications.SingleAsync()).Id,conversation.JobApplicationId);Assert.Single(message.Attachments);var download=await service.DownloadAttachmentAsync("owner",message.Id,message.Attachments.Single().Id,CancellationToken.None);Assert.NotNull(download);Assert.Equal("application/octet-stream",download!.ContentType);Assert.Equal(Encoding.UTF8.GetBytes("file-bytes"),download.Bytes);Assert.Null(await service.DownloadAttachmentAsync("intruder",message.Id,message.Attachments.Single().Id,CancellationToken.None));
    }

    [Fact]
    public async Task InboxQueries_AreScopedToAuthenticatedUser()
    {
        using var db=Context();var settings=Settings;var protector=new InboxTokenProtector(Options.Create(settings));var account=new ConnectedAccount{UserId="owner",Provider=MessageProvider.Gmail,ProviderAccountId="g",Address="g@example.com",State=ConnectedAccountState.Connected,EncryptedAccessToken=protector.Protect("a"),EncryptedRefreshToken=protector.Protect("r"),AccessTokenExpiresAtUtc=DateTime.UtcNow.AddHours(1)};db.ConnectedAccounts.Add(account);var conversation=new Conversation{UserId="owner",ConnectedAccount=account,Provider=MessageProvider.Gmail,ProviderConversationId="thread",ProviderThreadId="thread",Subject="Interview",RecruiterAddress="hr@example.com",LastMessageAtUtc=DateTime.UtcNow};db.Conversations.Add(conversation);db.UnifiedMessages.Add(new UnifiedMessage{UserId="owner",ConnectedAccount=account,Conversation=conversation,Provider=MessageProvider.Gmail,ProviderMessageId="m",SenderAddress="hr@example.com",SenderName="HR",Recipient="g@example.com",Subject="Interview",BodyText="Discuss role",ReceivedAtUtc=DateTime.UtcNow});await db.SaveChangesAsync();
        var service=new UnifiedInboxService(db,new GmailApiClient(new HttpClient(new FakeHandler(_=>new HttpResponseMessage(HttpStatusCode.OK))),Options.Create(settings)),new WhatsAppCloudApi(new HttpClient()),new LinkedInProviderAdapter(Options.Create(settings)),new InboxSyncQueue(),new CompanyResolverService(db),new MessageApplicationMatcherService(db),protector,new MockAiService(),Options.Create(settings),NullLogger<UnifiedInboxService>.Instance);
        Assert.Empty((await service.ListAsync("intruder",new InboxQueryDto(),CancellationToken.None)).Items);Assert.Null(await service.GetConversationAsync("intruder",conversation.Id,CancellationToken.None));Assert.Null(await service.GetMessageAsync("intruder",1,CancellationToken.None));
    }

    private static HttpResponseMessage Json(string value)=>new(HttpStatusCode.OK){Content=new StringContent(value,Encoding.UTF8,"application/json")};
    private sealed class FakeHandler(Func<HttpRequestMessage,HttpResponseMessage> handle):HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)=>Task.FromResult(handle(request));}
}
