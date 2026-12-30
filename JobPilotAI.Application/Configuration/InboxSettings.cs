namespace JobPilotAI.Application.Configuration;

public sealed class InboxSettings
{
    public const string SectionName = "Inbox";
    public int SyncIntervalMinutes { get; init; } = 10;
    public bool BackgroundSyncEnabled { get; init; }
    public int InitialSyncLimit { get; init; } = 100;
    public long MaxAttachmentSize { get; init; } = 10 * 1024 * 1024;
    public int FollowUpDefaultHours { get; init; } = 48;
    public int RetentionDays { get; init; }
    public string? EncryptionKey { get; init; }
    public GoogleSettings Google { get; init; } = new();
    public WhatsAppSettings WhatsApp { get; init; } = new();
    public LinkedInSettings LinkedIn { get; init; } = new();
    public string[] NaukriVerifiedSenderDomains { get; init; } = ["naukri.com", "naukri.co.in"];
}
public sealed class GoogleSettings { public string? ClientId { get; init; } public string? ClientSecret { get; init; } public string? RedirectUri { get; init; } }
public sealed class WhatsAppSettings { public string? BusinessAccountId { get; init; } public string? PhoneNumberId { get; init; } public string? AccessToken { get; init; } public string? VerifyToken { get; init; } public string? AppSecret { get; init; } public string? OwnerUserId { get; init; } public string GraphApiVersion { get; init; } = "v27.0"; }
public sealed class LinkedInSettings { public string? ClientId { get; init; } public string? ClientSecret { get; init; } public string? RedirectUri { get; init; } public string[] ApprovedScopes { get; init; } = []; public bool MessagingApproved { get; init; } }
