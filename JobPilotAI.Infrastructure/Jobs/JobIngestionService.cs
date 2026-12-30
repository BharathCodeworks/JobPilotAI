using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Domain.Entities;

namespace JobPilotAI.Infrastructure.Jobs;

public sealed class JobIngestionService : IJobIngestionService
{
    private readonly IReadOnlyList<IJobSourceProvider> _providers;
    private readonly IJobService _jobs;
    private readonly IRepository<JobIngestionRun> _runs;
    private readonly ILogger<JobIngestionService> _logger;

    public JobIngestionService(IEnumerable<IJobSourceProvider> providers, IJobService jobs, IRepository<JobIngestionRun> runs, ILogger<JobIngestionService> logger)
    { _providers = providers.ToArray(); _jobs = jobs; _runs = runs; _logger = logger; }

    public IReadOnlyList<JobSourceStatusDto> GetSources() => _providers.Select(provider => new JobSourceStatusDto(provider.Name, provider.IsConfigured, provider.IsMock, provider.Status)).ToArray();

    public async Task<IReadOnlyList<JobIngestionResultDto>> RunAllAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<JobIngestionResultDto>();
        foreach (var provider in _providers.Where(provider => provider.IsConfigured))
            results.Add(await RunAsync(provider.Name, cancellationToken));
        return results;
    }

    public async Task<JobIngestionResultDto> RunAsync(string providerName, CancellationToken cancellationToken = default)
    {
        var provider = _providers.FirstOrDefault(item => string.Equals(item.Name, providerName, StringComparison.OrdinalIgnoreCase));
        if (provider is null || !provider.IsConfigured)
            return new JobIngestionResultDto(providerName, false, 0, 0, provider?.Status ?? "Unknown job source.");

        var run = new JobIngestionRun { Provider = provider.Name, StartedAtUtc = DateTime.UtcNow };
        await _runs.AddAsync(run, cancellationToken);
        await _runs.SaveChangesAsync(cancellationToken);
        var added = 0;
        var duplicates = 0;
        try
        {
            foreach (var item in await FetchWithRetryAsync(provider, cancellationToken))
            {
                try { await _jobs.CreateAsync(item.Job, cancellationToken); added++; }
                catch (DuplicateJobException) { duplicates++; }
            }
            run.Succeeded = true;
            run.JobsFound = added;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            run.Succeeded = false;
            run.ErrorSummary = ex.GetType().Name;
            _logger.LogWarning("Job ingestion failed for {Provider}: {ErrorType}", provider.Name, ex.GetType().Name);
        }
        finally
        {
            run.CompletedAtUtc = DateTime.UtcNow;
            _runs.Update(run);
            await _runs.SaveChangesAsync(CancellationToken.None);
        }
        return new JobIngestionResultDto(provider.Name, run.Succeeded, added, duplicates, run.ErrorSummary);
    }

    private static async Task<IReadOnlyList<ProviderJob>> FetchWithRetryAsync(IJobSourceProvider provider, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await provider.FetchAsync(cancellationToken); }
            catch (Exception exception) when (exception is not OperationCanceledException && attempt < 3)
            { await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken); }
        }
    }
}
