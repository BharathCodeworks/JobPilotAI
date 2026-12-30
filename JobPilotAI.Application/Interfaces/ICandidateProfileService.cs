using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.DTOs.Common;

namespace JobPilotAI.Application.Interfaces;

public interface ICandidateProfileService
{
    Task<CandidateResponseDto?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default);

    Task<CandidateResponseDto?> GetCurrentAsync(string userId, CancellationToken cancellationToken = default);

    Task<IEnumerable<CandidateResponseDto>> GetAllAsync(string userId, CancellationToken cancellationToken = default);

    Task<CandidateResponseDto> CreateAsync(CreateCandidateDto candidate, string userId, CancellationToken cancellationToken = default);

    Task<CandidateResponseDto?> UpdateAsync(
        int id,
        UpdateCandidateDto candidate,
        string userId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<CandidateResponseDto>> GetPagedAsync(
    int pageNumber, int pageSize, string userId, CancellationToken cancellationToken = default);
    Task<PagedResult<CandidateResponseDto>> SearchAsync(CandidateSearchRequestDto request, string userId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default);
}
