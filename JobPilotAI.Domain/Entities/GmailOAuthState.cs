using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities;

public sealed class GmailOAuthState : BaseEntity
{
    public string StateHash { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string CodeVerifier { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
}
