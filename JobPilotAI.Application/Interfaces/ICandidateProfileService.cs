using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.DTOs.Common;

namespace JobPilotAI.Application.Interfaces;

public interface ICandidateProfileService
{
    Task<CandidateResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IEnumerable<CandidateResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<CandidateResponseDto> CreateAsync(CreateCandidateDto candidate, CancellationToken cancellationToken = default);

    Task<CandidateResponseDto?> UpdateAsync(
        int id,
        UpdateCandidateDto candidate,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CandidateResponseDto>> GetPagedAsync(
    int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
