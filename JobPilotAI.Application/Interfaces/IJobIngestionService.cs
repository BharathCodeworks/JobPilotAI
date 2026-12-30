using JobPilotAI.Application.DTOs.Jobs;

namespace JobPilotAI.Application.Interfaces;

public sealed record ProviderJob(JobUpsertDto Job);

public interface IJobSourceProvider
{
    string Name { get; }
    bool IsConfigured { get; }
    bool IsMock { get; }
    string Status { get; }
    Task<IReadOnlyList<ProviderJob>> FetchAsync(CancellationToken cancellationToken = default);
}

public interface IJobIngestionService
{
    IReadOnlyList<JobSourceStatusDto> GetSources();
    Task<IReadOnlyList<JobIngestionResultDto>> RunAllAsync(CancellationToken cancellationToken = default);
    Task<JobIngestionResultDto> RunAsync(string provider, CancellationToken cancellationToken = default);
}
