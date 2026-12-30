using JobPilotAI.Application.DTOs.Common;
using JobPilotAI.Application.DTOs.Jobs;

namespace JobPilotAI.Application.Interfaces;

public interface IJobService
{
    Task<JobResponseDto> CreateAsync(JobUpsertDto request, CancellationToken cancellationToken = default);
    Task<JobResponseDto?> UpdateAsync(int id, JobUpsertDto request, CancellationToken cancellationToken = default);
    Task<JobResponseDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<JobResponseDto>> SearchAsync(JobSearchRequestDto request, CancellationToken cancellationToken = default);
    Task<bool> ArchiveAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CompanyDto>> GetCompaniesAsync(string? search, CancellationToken cancellationToken = default);
    Task<CompanyDto> CreateCompanyAsync(CompanyUpsertDto request, CancellationToken cancellationToken = default);
    Task<bool> DeactivateCompanyAsync(int id, CancellationToken cancellationToken = default);
}
