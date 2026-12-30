using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class ConnectedAccount : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public MessageProvider Provider { get; set; }
    public ConnectedAccountState State { get; set; }
    public string ProviderAccountId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Scopes { get; set; } = string.Empty;
    public string? EncryptedAccessToken { get; set; }
    public string? EncryptedRefreshToken { get; set; }
    public DateTime? AccessTokenExpiresAtUtc { get; set; }
    public DateTime? LastSyncedAtUtc { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorSummary { get; set; }
    public DateTime? DisconnectedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
