using JobPilotAI.Domain.Common;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Domain.Entities;

public sealed class MessageSyncCheckpoint : BaseEntity
{
    public int ConnectedAccountId { get; set; }
    public ConnectedAccount? ConnectedAccount { get; set; }
    public MessageProvider Provider { get; set; }
    public string? Cursor { get; set; }
    public DateTime? LastSuccessfulSyncAtUtc { get; set; }
    public DateTime? LastAttemptAtUtc { get; set; }
    public string? LastErrorCode { get; set; }
}
