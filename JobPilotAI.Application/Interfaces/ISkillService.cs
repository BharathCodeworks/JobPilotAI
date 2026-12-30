using JobPilotAI.Application.DTOs.Skills;

namespace JobPilotAI.Application.Interfaces;

public interface ISkillService
{
    Task<IReadOnlyList<SkillDto>> SearchAsync(string? search, CancellationToken cancellationToken = default);
    Task<SkillDto> CreateMasterAsync(SkillUpsertDto request, CancellationToken cancellationToken = default);
    Task<SkillDto?> UpdateMasterAsync(int id, SkillUpsertDto request, CancellationToken cancellationToken = default);
    Task<bool> DeactivateMasterAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CandidateSkillDto>> GetCandidateSkillsAsync(string userId, int candidateId, CancellationToken cancellationToken = default);
    Task<CandidateSkillDto> AddCandidateSkillAsync(string userId, int candidateId, CandidateSkillRequestDto request, CancellationToken cancellationToken = default);
    Task<CandidateSkillDto?> UpdateCandidateSkillAsync(string userId, int candidateId, int linkId, CandidateSkillRequestDto request, CancellationToken cancellationToken = default);
    Task<bool> RemoveCandidateSkillAsync(string userId, int candidateId, int linkId, CancellationToken cancellationToken = default);
}
