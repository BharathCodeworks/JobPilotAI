using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities;

public sealed class RecruiterContact : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }
}
