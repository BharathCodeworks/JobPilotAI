namespace JobPilotAI.Infrastructure.Identity;

public sealed class StoredRefreshToken
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public Guid? TokenFamilyId { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
