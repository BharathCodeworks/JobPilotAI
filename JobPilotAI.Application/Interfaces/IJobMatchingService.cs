using JobPilotAI.Application.DTOs.Matches;
using JobPilotAI.Application.DTOs.Common;

namespace JobPilotAI.Application.Interfaces;

public interface IJobMatchingService
{
    Task<JobMatchDto> MatchAsync(string userId, int candidateId, int jobId, CancellationToken cancellationToken = default);
    Task<PagedResult<JobMatchDto>> GetRecommendationsAsync(string userId, int candidateId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
