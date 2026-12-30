using JobPilotAI.Application.Interfaces;

namespace JobPilotAI.Infrastructure.Jobs;

public sealed class UnavailableJobSourceProvider : IJobSourceProvider
{
    public string Name { get; }
    public bool IsConfigured => false;
    public bool IsMock => false;
    public string Status => "Unavailable: integration requires an approved API/feed and credentials.";

    public UnavailableJobSourceProvider(string name) => Name = name;

    public Task<IReadOnlyList<ProviderJob>> FetchAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ProviderJob>>([]);
}
