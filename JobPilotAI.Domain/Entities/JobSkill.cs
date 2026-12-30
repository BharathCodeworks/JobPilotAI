using JobPilotAI.Domain.Common;

namespace JobPilotAI.Domain.Entities;

public class JobSkill : BaseEntity
{
    public int JobId { get; set; }
    public int SkillId { get; set; }
    public bool IsRequired { get; set; } = true;
    public Job Job { get; set; } = null!;
    public Skill Skill { get; set; } = null!;
}
