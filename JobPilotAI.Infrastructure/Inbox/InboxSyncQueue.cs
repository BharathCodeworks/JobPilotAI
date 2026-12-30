using System.Collections.Concurrent;
using System.Threading.Channels;
using JobPilotAI.Application.Interfaces;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed class InboxSyncQueue : IInboxSyncQueue
{
    private readonly Channel<InboxSyncRequest> _channel=Channel.CreateBounded<InboxSyncRequest>(new BoundedChannelOptions(256){FullMode=BoundedChannelFullMode.Wait,SingleReader=true,SingleWriter=false});
    private readonly ConcurrentDictionary<string,byte> _pending=new(StringComparer.Ordinal);
    public bool TryEnqueue(InboxSyncRequest request){var key=$"{request.UserId}:{request.AccountId}";if(!_pending.TryAdd(key,0))return false;if(_channel.Writer.TryWrite(request))return true;_pending.TryRemove(key,out _);return false;}
    public IAsyncEnumerable<InboxSyncRequest> ReadAllAsync(CancellationToken ct)=>_channel.Reader.ReadAllAsync(ct);
    public void Complete(InboxSyncRequest request)=>_pending.TryRemove($"{request.UserId}:{request.AccountId}",out _);
}
