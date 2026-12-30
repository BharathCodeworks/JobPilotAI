using System.Net.Http.Headers;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using JobPilotAI.Application.Configuration;
using Microsoft.Extensions.Options;
using JobPilotAI.Application.Exceptions;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed class WhatsAppCloudApi(HttpClient http, IOptions<InboxSettings>? options = null)
{
    private string Version => options?.Value.WhatsApp.GraphApiVersion ?? "v27.0";
    public async Task<(string DisplayName, string DisplayNumber)> VerifyAccountAsync(string accessToken, string phoneNumberId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://graph.facebook.com/{Version}/{Uri.EscapeDataString(phoneNumberId)}?fields=id,display_phone_number,verified_name");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new WhatsAppApiException((int)response.StatusCode, response.StatusCode == HttpStatusCode.TooManyRequests ? "WhatsApp account verification was rate limited." : "WhatsApp account verification failed.");
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var root = json.RootElement;
        if (!root.TryGetProperty("id", out var id) || !string.Equals(id.GetString(), phoneNumberId, StringComparison.Ordinal)) throw new WhatsAppApiException(502, "WhatsApp returned a different phone number account.");
        return (root.TryGetProperty("verified_name", out var name) ? name.GetString() ?? "WhatsApp Business" : "WhatsApp Business", root.TryGetProperty("display_phone_number", out var number) ? number.GetString() ?? phoneNumberId : phoneNumberId);
    }
    public async Task<string> SendTextAsync(string accessToken, string phoneNumberId, string recipient, string body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/{Version}/{Uri.EscapeDataString(phoneNumberId)}/messages"); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken); request.Content = JsonContent.Create(new { messaging_product = "whatsapp", recipient_type = "individual", to = recipient, type = "text", text = new { preview_url = false, body } }); using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new WhatsAppApiException((int)response.StatusCode, response.StatusCode == System.Net.HttpStatusCode.TooManyRequests ? "WhatsApp rate limit reached." : "WhatsApp message send failed.");
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct); return json.RootElement.GetProperty("messages")[0].GetProperty("id").GetString() ?? throw new InvalidDataException("WhatsApp response did not include a message id.");
    }
    public async Task<(byte[] Bytes, string ContentType)> DownloadMediaAsync(string accessToken, string mediaId, long maxBytes, CancellationToken ct)
    {
        using var metadataRequest = new HttpRequestMessage(HttpMethod.Get, $"https://graph.facebook.com/{Version}/{Uri.EscapeDataString(mediaId)}");
        metadataRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var metadataResponse = await http.SendAsync(metadataRequest, ct);
        if (!metadataResponse.IsSuccessStatusCode) throw new WhatsAppApiException((int)metadataResponse.StatusCode, "WhatsApp media metadata request failed.");
        using var metadata = await JsonDocument.ParseAsync(await metadataResponse.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var root = metadata.RootElement;
        var declaredSize = root.TryGetProperty("file_size", out var size) && size.TryGetInt64(out var parsedSize) ? parsedSize : 0;
        if (declaredSize > maxBytes) throw new InvalidOperationException("Attachment exceeds the configured download size.");
        if (!root.TryGetProperty("url", out var urlValue) || !Uri.TryCreate(urlValue.GetString(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !IsTrustedMediaHost(uri.Host)) throw new WhatsAppApiException(502, "WhatsApp returned an invalid media URL.");
        using var mediaRequest = new HttpRequestMessage(HttpMethod.Get, uri);
        mediaRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var mediaResponse = await http.SendAsync(mediaRequest, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!mediaResponse.IsSuccessStatusCode) throw new WhatsAppApiException((int)mediaResponse.StatusCode, "WhatsApp media download failed.");
        if (mediaResponse.Content.Headers.ContentLength is long contentLength && contentLength > maxBytes) throw new InvalidOperationException("Attachment exceeds the configured download size.");
        await using var stream = await mediaResponse.Content.ReadAsStreamAsync(ct);
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        while (true)
        {
            var read = await stream.ReadAsync(buffer, ct);
            if (read == 0) break;
            if (output.Length + read > maxBytes) throw new InvalidOperationException("Attachment exceeds the configured download size.");
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
        }
        var contentType = root.TryGetProperty("mime_type", out var mime) ? mime.GetString() : null;
        return (output.ToArray(), string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
    }
    private static bool IsTrustedMediaHost(string host) => host.Equals("lookaside.fbsbx.com", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".fbcdn.net", StringComparison.OrdinalIgnoreCase);
}
public sealed class WhatsAppApiException(int statusCode, string message) : Exception(message) { public int StatusCode { get; } = statusCode; }

public sealed class WhatsAppWebhookProcessor : JobPilotAI.Application.Interfaces.IWhatsAppWebhookProcessor
{
    private readonly JobPilotAI.Infrastructure.Persistence.JobPilotDbContext _db; private readonly InboxSettings _settings; private readonly IInboxTokenProtector _protector; private readonly ILogger<WhatsAppWebhookProcessor> _logger;
    public WhatsAppWebhookProcessor(JobPilotAI.Infrastructure.Persistence.JobPilotDbContext db, IOptions<InboxSettings> settings, IInboxTokenProtector protector, ILogger<WhatsAppWebhookProcessor> logger) { _db=db;_settings=settings.Value;_protector=protector;_logger=logger; }
    private WhatsAppSettings Config => _settings.WhatsApp;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Config.BusinessAccountId)&&!string.IsNullOrWhiteSpace(Config.AccessToken)&&!string.IsNullOrWhiteSpace(Config.VerifyToken)&&!string.IsNullOrWhiteSpace(Config.AppSecret)&&!string.IsNullOrWhiteSpace(Config.PhoneNumberId)&&!string.IsNullOrWhiteSpace(Config.OwnerUserId)&&_protector.IsConfigured;
    public bool VerifySignature(string signature,string rawBody)
    {
        if(!IsConfigured||!signature.StartsWith("sha256=",StringComparison.OrdinalIgnoreCase))return false;
        try{var provided=Convert.FromHexString(signature[7..]);var expected=HMACSHA256.HashData(Encoding.UTF8.GetBytes(Config.AppSecret!),Encoding.UTF8.GetBytes(rawBody));return CryptographicOperations.FixedTimeEquals(provided,expected);}catch(FormatException){return false;}
    }
    public Task<string> VerifyChallengeAsync(string mode,string token,string challenge,CancellationToken ct)
    {ct.ThrowIfCancellationRequested();if(!IsConfigured)throw new InvalidOperationException("WhatsApp webhook is not configured.");if(mode!="subscribe"||!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token),Encoding.UTF8.GetBytes(Config.VerifyToken!)))throw new InvalidCredentialsException();return Task.FromResult(challenge);}
    public async Task ProcessAsync(string rawBody,CancellationToken ct)
    {
        if(!IsConfigured)throw new InvalidOperationException("WhatsApp webhook is not configured.");using var doc=JsonDocument.Parse(rawBody);if(!doc.RootElement.TryGetProperty("entry",out var entries))return;
        foreach(var entry in entries.EnumerateArray())if(entry.TryGetProperty("changes",out var changes))foreach(var change in changes.EnumerateArray())if(change.TryGetProperty("value",out var value))
        {
            var phoneId=value.TryGetProperty("metadata",out var metadata)&&metadata.TryGetProperty("phone_number_id",out var pn)?pn.GetString():null;if(phoneId!=Config.PhoneNumberId)continue;
            if(value.TryGetProperty("messages",out var messages))foreach(var msg in messages.EnumerateArray())await ProcessMessageAsync(msg,value,phoneId!,ct);
            if(value.TryGetProperty("statuses",out var statuses))foreach(var status in statuses.EnumerateArray())await ProcessStatusAsync(status,phoneId!,ct);
        }
    }
    private async Task ProcessMessageAsync(JsonElement msg,JsonElement value,string phoneId,CancellationToken ct)
    {
        var id=msg.TryGetProperty("id",out var mid)?mid.GetString():null;var from=msg.TryGetProperty("from",out var fr)?fr.GetString():null;if(string.IsNullOrWhiteSpace(id)||string.IsNullOrWhiteSpace(from))return;
        var account=await EnsureAccountAsync(phoneId,ct);if(account is null)return;var eventId="message:"+id;if(await _db.MessageWebhookEvents.AnyAsync(x=>x.Provider==JobPilotAI.Domain.Enums.MessageProvider.WhatsApp&&x.ProviderEventId==eventId,ct))return;
        var text=msg.TryGetProperty("text",out var body)&&body.TryGetProperty("body",out var t)?t.GetString()??"":"[WhatsApp message type: "+(msg.TryGetProperty("type",out var type)?type.GetString():"unknown")+"]";
        var unix=msg.TryGetProperty("timestamp",out var ts)&&long.TryParse(ts.GetString(),out var seconds)?seconds:DateTimeOffset.UtcNow.ToUnixTimeSeconds();var received=DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime;
        var name=string.Empty;if(value.TryGetProperty("contacts",out var contacts)&&contacts.GetArrayLength()>0&&contacts[0].TryGetProperty("profile",out var prof)&&prof.TryGetProperty("name",out var nm))name=nm.GetString()??"";
        var conversation=await _db.Conversations.SingleOrDefaultAsync(x=>x.ConnectedAccountId==account.Id&&x.ProviderConversationId==from,ct);
        if(conversation is null){conversation=new(){UserId=account.UserId,ConnectedAccountId=account.Id,Provider=JobPilotAI.Domain.Enums.MessageProvider.WhatsApp,ProviderConversationId=from,Subject="WhatsApp conversation",RecruiterName=name,RecruiterAddress=from,State=JobPilotAI.Domain.Enums.ConversationState.WaitingForCandidate,LastMessageAtUtc=received};_db.Conversations.Add(conversation);}else{conversation.LastMessageAtUtc=received;conversation.State=JobPilotAI.Domain.Enums.ConversationState.WaitingForCandidate;if(!string.IsNullOrWhiteSpace(name))conversation.RecruiterName=name;}
        _db.MessageWebhookEvents.Add(new(){Provider=JobPilotAI.Domain.Enums.MessageProvider.WhatsApp,ProviderEventId=eventId,ProviderAccountId=phoneId,ReceivedAtUtc=DateTime.UtcNow,Processed=true});
        var unified=new JobPilotAI.Domain.Entities.UnifiedMessage{UserId=account.UserId,ConnectedAccountId=account.Id,Conversation=conversation,Provider=JobPilotAI.Domain.Enums.MessageProvider.WhatsApp,ProviderMessageId=id,ProviderThreadId=from,SenderName=name,SenderAddress=from,Recipient=phoneId,Subject="WhatsApp conversation",BodyText=text,ReceivedAtUtc=received,Direction=JobPilotAI.Domain.Enums.MessageDirection.Incoming,IsRead=false,Category=JobPilotAI.Domain.Enums.MessageCategory.General};
        var mediaType=msg.TryGetProperty("type",out var mt)?mt.GetString():null;if(mediaType is "image" or "document" or "audio" or "video"&&msg.TryGetProperty(mediaType,out var media)){var mediaId=media.TryGetProperty("id",out var mediaIdValue)?mediaIdValue.GetString():null;if(!string.IsNullOrWhiteSpace(mediaId)){var file=media.TryGetProperty("filename",out var fileValue)?fileValue.GetString():$"whatsapp-{mediaType}";var contentType=media.TryGetProperty("mime_type",out var mimeValue)?mimeValue.GetString():"application/octet-stream";var size=media.TryGetProperty("file_size",out var sizeValue)&&sizeValue.TryGetInt64(out var mediaSize)?mediaSize:0;unified.Attachments.Add(new(){UserId=account.UserId,ProviderAttachmentId=mediaId,FileName=Path.GetFileName(file??$"whatsapp-{mediaType}"),ContentType=contentType??"application/octet-stream",SizeBytes=size,IsAvailableForDownload=true});}}
        _db.UnifiedMessages.Add(unified);
        try{await _db.SaveChangesAsync(ct);}catch(DbUpdateException){if(!await _db.MessageWebhookEvents.AnyAsync(x=>x.Provider==JobPilotAI.Domain.Enums.MessageProvider.WhatsApp&&x.ProviderEventId==eventId,ct))throw;}
    }
    private async Task ProcessStatusAsync(JsonElement status,string phoneId,CancellationToken ct)
    {
        var messageId=status.TryGetProperty("id",out var id)?id.GetString():null;var state=status.TryGetProperty("status",out var st)?st.GetString():null;if(string.IsNullOrWhiteSpace(messageId)||string.IsNullOrWhiteSpace(state))return;
        var stamp=status.TryGetProperty("timestamp",out var ts)?ts.GetString():"";var eventId=$"status:{messageId}:{state}:{stamp}";if(await _db.MessageWebhookEvents.AnyAsync(x=>x.Provider==JobPilotAI.Domain.Enums.MessageProvider.WhatsApp&&x.ProviderEventId==eventId,ct))return;
        var message=await _db.UnifiedMessages.SingleOrDefaultAsync(x=>x.Provider==JobPilotAI.Domain.Enums.MessageProvider.WhatsApp&&x.ProviderMessageId==messageId&&x.ConnectedAccount!.ProviderAccountId==phoneId,ct);
        _db.MessageWebhookEvents.Add(new(){Provider=JobPilotAI.Domain.Enums.MessageProvider.WhatsApp,ProviderEventId=eventId,ProviderAccountId=phoneId,ReceivedAtUtc=DateTime.UtcNow,Processed=true});
        if(message is not null){var when=long.TryParse(stamp,out var seconds)?DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime:DateTime.UtcNow;_db.MessageDeliveryStatuses.Add(new(){UnifiedMessageId=message.Id,Provider=JobPilotAI.Domain.Enums.MessageProvider.WhatsApp,Status=state,StatusAtUtc=when,ErrorCode=status.TryGetProperty("errors",out var errors)&&errors.GetArrayLength()>0&&errors[0].TryGetProperty("code",out var code)?code.ToString():null});}
        try{await _db.SaveChangesAsync(ct);}catch(DbUpdateException){if(!await _db.MessageWebhookEvents.AnyAsync(x=>x.Provider==JobPilotAI.Domain.Enums.MessageProvider.WhatsApp&&x.ProviderEventId==eventId,ct))throw;}
    }
    private async Task<JobPilotAI.Domain.Entities.ConnectedAccount?> EnsureAccountAsync(string phoneId,CancellationToken ct)
    {
        return await _db.ConnectedAccounts.SingleOrDefaultAsync(x=>x.UserId==Config.OwnerUserId&&x.Provider==JobPilotAI.Domain.Enums.MessageProvider.WhatsApp&&x.ProviderAccountId==phoneId&&x.State==JobPilotAI.Domain.Enums.ConnectedAccountState.Connected&&x.DisconnectedAtUtc==null,ct);
    }
}
