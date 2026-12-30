using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities;

public sealed class MessageAttachment : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public int UnifiedMessageId { get; set; }
    public UnifiedMessage? Message { get; set; }
    public string ProviderAttachmentId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string? StorageKey { get; set; }
    public bool IsAvailableForDownload { get; set; }
}
