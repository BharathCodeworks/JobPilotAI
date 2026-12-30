using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using JobPilotAI.Application.Configuration;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed record GmailTokens(string AccessToken, string? RefreshToken, DateTime? ExpiresAtUtc, string? Scope);
public sealed record GmailAttachment(string Id, string FileName, string ContentType, long SizeBytes);
public sealed record GmailMessage(string Id, string ThreadId, string? InternetMessageId, string SenderName, string SenderAddress, string Recipient, string Subject, string BodyText, DateTime ReceivedAtUtc, bool IsRead, bool IsStarred, IReadOnlyList<GmailAttachment> Attachments);
public sealed record GmailSyncPage(IReadOnlyList<GmailMessage> Messages, string HistoryId);

public sealed class GmailApiClient
{
    internal const string ReadModifyScope = "https://www.googleapis.com/auth/gmail.modify";
    internal const string SendScope = "https://www.googleapis.com/auth/gmail.send";
    private readonly HttpClient _http; private readonly GoogleSettings _settings; private readonly int _initialLimit;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_settings.ClientId) && !string.IsNullOrWhiteSpace(_settings.ClientSecret) && Uri.TryCreate(_settings.RedirectUri, UriKind.Absolute, out _);
    public GmailApiClient(HttpClient http, IOptions<InboxSettings> settings) { _http = http; _settings = settings.Value.Google; _initialLimit = Math.Clamp(settings.Value.InitialSyncLimit, 1, 500); }

    public string CreateAuthorizationUrl(string state, string codeChallenge)
    {
        EnsureConfigured();
        var query = new Dictionary<string, string?> { ["client_id"] = _settings.ClientId, ["redirect_uri"] = _settings.RedirectUri, ["response_type"] = "code", ["scope"] = $"{ReadModifyScope} {SendScope}", ["access_type"] = "offline", ["prompt"] = "consent", ["include_granted_scopes"] = "true", ["state"] = state, ["code_challenge"] = codeChallenge, ["code_challenge_method"] = "S256" };
        return QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth", query);
    }
    public async Task<GmailTokens> ExchangeCodeAsync(string code, string verifier, CancellationToken ct)
    {
        EnsureConfigured(); using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["code"] = code, ["client_id"] = _settings.ClientId!, ["client_secret"] = _settings.ClientSecret!, ["redirect_uri"] = _settings.RedirectUri!, ["grant_type"] = "authorization_code", ["code_verifier"] = verifier });
        using var response = await _http.PostAsync("https://oauth2.googleapis.com/token", content, ct); var json = await ReadJsonOrThrow(response, "Gmail OAuth code exchange", ct);
        return ParseTokens(json, null);
    }
    public async Task<GmailTokens> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["client_id"] = _settings.ClientId!, ["client_secret"] = _settings.ClientSecret!, ["refresh_token"] = refreshToken, ["grant_type"] = "refresh_token" });
        using var response = await _http.PostAsync("https://oauth2.googleapis.com/token", content, ct); var json = await ReadJsonOrThrow(response, "Gmail token refresh", ct);
        return ParseTokens(json, refreshToken);
    }
    public async Task<(string Email, string HistoryId)> GetProfileAsync(string accessToken, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, "https://gmail.googleapis.com/gmail/v1/users/me/profile", accessToken); using var response = await _http.SendAsync(request, ct); using var json = await ReadJsonOrThrow(response, "Gmail profile", ct);
        return (json.RootElement.GetProperty("emailAddress").GetString() ?? string.Empty, json.RootElement.GetProperty("historyId").GetString() ?? "0");
    }
    public async Task<GmailSyncPage> SyncAsync(string accessToken, string? historyId, CancellationToken ct)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal); string newHistoryId = historyId ?? "0";
        if (!string.IsNullOrWhiteSpace(historyId))
        {
            try
            {
                string? pageToken=null;do{var query=new Dictionary<string,string?>{["startHistoryId"]=historyId,["historyTypes"]="messageAdded",["maxResults"]=_initialLimit.ToString()};if(pageToken is not null)query["pageToken"]=pageToken;var url=QueryHelpers.AddQueryString("https://gmail.googleapis.com/gmail/v1/users/me/history",query);using var request=CreateRequest(HttpMethod.Get,url,accessToken);using var response=await _http.SendAsync(request,ct);using var json=await ReadJsonOrThrow(response,"Gmail history",ct);if(json.RootElement.TryGetProperty("history",out var history))foreach(var h in history.EnumerateArray())if(h.TryGetProperty("messagesAdded",out var added))foreach(var m in added.EnumerateArray())if(m.TryGetProperty("message",out var msg)&&msg.TryGetProperty("id",out var id))ids.Add(id.GetString()!);if(json.RootElement.TryGetProperty("historyId",out var hi))newHistoryId=hi.GetString()??newHistoryId;pageToken=json.RootElement.TryGetProperty("nextPageToken",out var next)?next.GetString():null;}while(!string.IsNullOrWhiteSpace(pageToken));
            }
            catch (GmailApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound) { historyId = null; }
        }
        if (string.IsNullOrWhiteSpace(historyId))
        {
            var url = QueryHelpers.AddQueryString("https://gmail.googleapis.com/gmail/v1/users/me/messages", new Dictionary<string, string?> { ["maxResults"] = _initialLimit.ToString(), ["q"] = "in:anywhere -in:spam -in:trash {interview recruiter recruiting recruitment hiring application assessment offer naukri candidate resume cv position}" });
            using var request = CreateRequest(HttpMethod.Get, url, accessToken); using var response = await _http.SendAsync(request, ct); using var json = await ReadJsonOrThrow(response, "Gmail initial sync", ct);
            if (json.RootElement.TryGetProperty("messages", out var messages)) foreach (var item in messages.EnumerateArray()) if (item.TryGetProperty("id", out var id)) ids.Add(id.GetString()!);
            var profile = await GetProfileAsync(accessToken, ct); newHistoryId = profile.HistoryId;
        }
        var output = new List<GmailMessage>(); foreach (var id in ids) { ct.ThrowIfCancellationRequested(); output.Add(await GetMessageAsync(accessToken, id, ct)); }
        return new GmailSyncPage(output, newHistoryId);
    }
    public async Task<GmailMessage> GetMessageAsync(string accessToken, string id, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, $"https://gmail.googleapis.com/gmail/v1/users/me/messages/{Uri.EscapeDataString(id)}?format=full", accessToken); using var response = await _http.SendAsync(request, ct); using var json = await ReadJsonOrThrow(response, "Gmail message", ct);
        var root = json.RootElement; var payload = root.GetProperty("payload"); var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (payload.TryGetProperty("headers", out var hs)) foreach (var h in hs.EnumerateArray()) if (h.TryGetProperty("name", out var n) && h.TryGetProperty("value", out var v)) headers[n.GetString() ?? ""] = v.GetString() ?? "";
        var from = ParseAddress(headers.GetValueOrDefault("From", "")); var labels = root.TryGetProperty("labelIds", out var l) ? l.EnumerateArray().Select(x => x.GetString()).ToHashSet(StringComparer.Ordinal) : new HashSet<string?>();
        var attachments = new List<GmailAttachment>(); var body = ExtractBody(payload, attachments); var epoch = root.TryGetProperty("internalDate", out var date) && long.TryParse(date.GetString(), out var millis) ? DateTimeOffset.FromUnixTimeMilliseconds(millis).UtcDateTime : DateTime.UtcNow;
        return new GmailMessage(id, root.GetProperty("threadId").GetString() ?? id, headers.GetValueOrDefault("Message-ID"), from.Name, from.Address, headers.GetValueOrDefault("To", ""), headers.GetValueOrDefault("Subject", ""), body, epoch, !labels.Contains("UNREAD"), labels.Contains("STARRED"), attachments);
    }
    public async Task<string> SendReplyAsync(string accessToken, string threadId, string to, string subject, string body, string? inReplyTo, CancellationToken ct)
    {
        if(to.Contains('\r')||to.Contains('\n')||subject.Contains('\r')||subject.Contains('\n')||inReplyTo?.Contains('\r')==true||inReplyTo?.Contains('\n')==true)throw new InvalidOperationException("Email reply headers are invalid.");try{_ = new System.Net.Mail.MailAddress(to);}catch(FormatException){throw new InvalidOperationException("Recruiter email address is invalid.");}
        var references=string.IsNullOrWhiteSpace(inReplyTo)?string.Empty:$"In-Reply-To: {inReplyTo}\r\nReferences: {inReplyTo}\r\n";
        var mime = $"To: {to}\r\nSubject: {subject}\r\n{references}Content-Type: text/plain; charset=utf-8\r\n\r\n{body}";
        var raw = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(mime)); using var request = CreateRequest(HttpMethod.Post, "https://gmail.googleapis.com/gmail/v1/users/me/messages/send", accessToken); request.Content = JsonContent.Create(new { raw, threadId }); using var response = await _http.SendAsync(request, ct); using var json = await ReadJsonOrThrow(response, "Gmail reply", ct); return json.RootElement.GetProperty("id").GetString() ?? throw new InvalidDataException("Gmail reply response omitted its message id.");
    }
    public async Task SetReadAsync(string accessToken, string messageId, bool isRead, CancellationToken ct)
    {
        object payload = isRead ? new { removeLabelIds = new[] { "UNREAD" } } : new { addLabelIds = new[] { "UNREAD" } }; using var request = CreateRequest(HttpMethod.Post, $"https://gmail.googleapis.com/gmail/v1/users/me/messages/{Uri.EscapeDataString(messageId)}/modify", accessToken); request.Content = JsonContent.Create(payload); using var response = await _http.SendAsync(request, ct); using var _ = await ReadJsonOrThrow(response, "Gmail read state", ct);
    }
    public async Task<byte[]> GetAttachmentAsync(string accessToken,string messageId,string attachmentId,long maxBytes,CancellationToken ct)
    {
        using var request=CreateRequest(HttpMethod.Get,$"https://gmail.googleapis.com/gmail/v1/users/me/messages/{Uri.EscapeDataString(messageId)}/attachments/{Uri.EscapeDataString(attachmentId)}",accessToken);using var response=await _http.SendAsync(request,ct);using var json=await ReadJsonOrThrow(response,"Gmail attachment",ct);var data=json.RootElement.GetProperty("data").GetString()??string.Empty;var bytes=WebEncoders.Base64UrlDecode(data);if(bytes.LongLength>maxBytes)throw new InvalidOperationException("Attachment exceeds the configured download size.");return bytes;
    }
    public async Task SetStarredAsync(string accessToken, string messageId, bool starred, CancellationToken ct)
    {
        object payload = starred ? new { addLabelIds = new[] { "STARRED" } } : new { removeLabelIds = new[] { "STARRED" } }; using var request = CreateRequest(HttpMethod.Post, $"https://gmail.googleapis.com/gmail/v1/users/me/messages/{Uri.EscapeDataString(messageId)}/modify", accessToken); request.Content = JsonContent.Create(payload); using var response = await _http.SendAsync(request, ct); using var _ = await ReadJsonOrThrow(response, "Gmail star state", ct);
    }
    public async Task SetArchivedAsync(string accessToken, string messageId, bool archived, CancellationToken ct)
    {
        object payload = archived ? new { removeLabelIds = new[] { "INBOX" } } : new { addLabelIds = new[] { "INBOX" } }; using var request = CreateRequest(HttpMethod.Post, $"https://gmail.googleapis.com/gmail/v1/users/me/messages/{Uri.EscapeDataString(messageId)}/modify", accessToken); request.Content = JsonContent.Create(payload); using var response = await _http.SendAsync(request, ct); using var _ = await ReadJsonOrThrow(response, "Gmail archive state", ct);
    }
    public async Task RevokeAsync(string token, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = token }); using var response = await _http.PostAsync("https://oauth2.googleapis.com/revoke", content, ct); if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest) throw new GmailApiException(response.StatusCode, "Gmail token revoke", "Provider token revocation failed.");
    }
    private static string ExtractBody(JsonElement node, List<GmailAttachment> attachments)
    {
        var parts = new List<string>(); if (node.TryGetProperty("filename", out var filename) && filename.GetString() is { Length: > 0 } name && node.TryGetProperty("body", out var attachmentBody) && attachmentBody.TryGetProperty("attachmentId", out var aid)) attachments.Add(new GmailAttachment(aid.GetString() ?? "", name, node.TryGetProperty("mimeType", out var mt) ? mt.GetString() ?? "application/octet-stream" : "application/octet-stream", attachmentBody.TryGetProperty("size", out var sz) ? sz.GetInt64() : 0));
        if (node.TryGetProperty("mimeType", out var mime) && mime.GetString() == "text/plain" && node.TryGetProperty("body", out var body) && body.TryGetProperty("data", out var data)) { try { parts.Add(Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(data.GetString() ?? ""))); } catch (FormatException) { } }
        if (node.TryGetProperty("parts", out var children)) foreach (var child in children.EnumerateArray()) parts.Add(ExtractBody(child, attachments));
        return string.Join("\n", parts.Where(x => !string.IsNullOrWhiteSpace(x))).Trim();
    }
    private static (string Name, string Address) ParseAddress(string value) { var left = value.LastIndexOf('<'); var right = value.LastIndexOf('>'); return left >= 0 && right > left ? (value[..left].Trim().Trim('"'), value[(left + 1)..right].Trim()) : (value, value.Trim()); }
    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string token) { var request = new HttpRequestMessage(method, url); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token); return request; }
    private static GmailTokens ParseTokens(JsonDocument json, string? priorRefresh) { var root = json.RootElement; return new GmailTokens(root.GetProperty("access_token").GetString()!, root.TryGetProperty("refresh_token", out var refresh) ? refresh.GetString() : priorRefresh, DateTime.UtcNow.AddSeconds(root.TryGetProperty("expires_in", out var expires) ? expires.GetInt32() : 3600), root.TryGetProperty("scope", out var scope) ? scope.GetString() : null); }
    private static async Task<JsonDocument> ReadJsonOrThrow(HttpResponseMessage response, string operation, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode) { var code = response.StatusCode; var summary = code == HttpStatusCode.TooManyRequests ? "Provider rate limit reached." : code is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden ? "Provider authorization expired or was revoked." : "Provider request failed."; throw new GmailApiException(code, operation, summary); }
        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
    }
    private void EnsureConfigured() { if (!IsConfigured) throw new InvalidOperationException("Gmail OAuth is not configured."); }
}
public sealed class GmailApiException(HttpStatusCode statusCode, string operation, string message) : Exception(message) { public HttpStatusCode StatusCode { get; } = statusCode; public string Operation { get; } = operation; }
