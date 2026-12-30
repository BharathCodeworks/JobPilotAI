using JobPilotAI.Application.Configuration;
using JobPilotAI.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed class InboxSyncWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;private readonly IInboxSyncQueue _queue;private readonly ILogger<InboxSyncWorker> _logger;private readonly TimeSpan _interval;private readonly bool _scheduledEnabled;private readonly SemaphoreSlim _gate=new(1,1);
    public InboxSyncWorker(IServiceScopeFactory scopeFactory,IInboxSyncQueue queue,IOptions<InboxSettings> settings,ILogger<InboxSyncWorker> logger){_scopeFactory=scopeFactory;_queue=queue;_logger=logger;_interval=TimeSpan.FromMinutes(Math.Clamp(settings.Value.SyncIntervalMinutes,1,1440));_scheduledEnabled=settings.Value.BackgroundSyncEnabled;}
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var queueTask=ProcessQueueAsync(stoppingToken);if(!_scheduledEnabled){await queueTask;return;}var scheduledTask=RunScheduleAsync(stoppingToken);await Task.WhenAll(queueTask,scheduledTask);
    }
    private async Task ProcessQueueAsync(CancellationToken ct)
    {
        await foreach(var request in _queue.ReadAllAsync(ct))try{await using var scope=_scopeFactory.CreateAsyncScope();await scope.ServiceProvider.GetRequiredService<IMessageSyncWorkerService>().SyncAccountAsync(request.UserId,request.AccountId,ct);}catch(OperationCanceledException)when(ct.IsCancellationRequested){break;}catch(Exception ex){_logger.LogWarning("Manual inbox sync failed for account {AccountId} with error type {ErrorType}.",request.AccountId,ex.GetType().Name);}finally{_queue.Complete(request);}
    }
    private async Task RunScheduleAsync(CancellationToken ct)
    {
        using var timer=new PeriodicTimer(_interval);while(await timer.WaitForNextTickAsync(ct)){if(!await _gate.WaitAsync(0,ct))continue;try{await using var scope=_scopeFactory.CreateAsyncScope();await scope.ServiceProvider.GetRequiredService<IMessageSyncWorkerService>().SyncConnectedAccountsAsync(ct);}catch(OperationCanceledException)when(ct.IsCancellationRequested){break;}catch(Exception ex){_logger.LogError(ex,"Scheduled inbox sync iteration failed with error type {ErrorType}.",ex.GetType().Name);}finally{_gate.Release();}}
    }
}
