using JobPilotAI.Application.Interfaces;

namespace JobPilotAI.Infrastructure.Jobs;

public sealed class JobDiscoveryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<JobDiscoveryWorker> _logger;
    private readonly TimeSpan _interval;
    private readonly SemaphoreSlim _runGate = new(1, 1);

    public JobDiscoveryWorker(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<JobDiscoveryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _interval = TimeSpan.FromHours(Math.Clamp(configuration.GetValue("BackgroundJobs:DiscoveryIntervalHours", 6), 1, 168));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (!await _runGate.WaitAsync(0, stoppingToken)) continue;
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var ingestion = scope.ServiceProvider.GetRequiredService<IJobIngestionService>();
                var results = await ingestion.RunAllAsync(stoppingToken);
                await scope.ServiceProvider.GetRequiredService<JobAlertNotificationDispatcher>().DispatchAsync(stoppingToken);
                _logger.LogInformation("Background job discovery completed for {ProviderCount} configured providers.", results.Count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception) { _logger.LogError(exception, "Background job discovery failed."); }
            finally { _runGate.Release(); }
        }
    }
}
