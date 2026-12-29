using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.DTOs.Common;

namespace JobPilotAI.Application.Interfaces;

public interface ICandidateProfileService
{
    Task<CandidateResponseDto?> GetByIdAsync(int id);

    Task<IEnumerable<CandidateResponseDto>> GetAllAsync();

    Task<CandidateResponseDto> CreateAsync(CreateCandidateDto candidate);

    Task<CandidateResponseDto?> UpdateAsync(
        int id,
        UpdateCandidateDto candidate);

    Task<PagedResult<CandidateResponseDto>> GetPagedAsync(
    int pageNumber, int pageSize);
    Task<bool> DeleteAsync(int id);
}