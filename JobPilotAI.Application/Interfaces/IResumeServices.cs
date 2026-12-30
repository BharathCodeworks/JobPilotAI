namespace JobPilotAI.Application.Interfaces;

public interface IResumeStorage
{
    Task<string> SaveAsync(Stream content, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}

public interface IResumeTextExtractor
{
    Task<ResumeExtractedInfo> ExtractAsync(Stream content, string extension, CancellationToken cancellationToken = default);
}

public sealed record ResumeExtractedInfo(string? Email, string? Phone, string? Summary,
    IReadOnlyList<string> Experience, IReadOnlyList<string> Education, IReadOnlyList<string> Skills,
    IReadOnlyList<string> Certifications, IReadOnlyList<string> Projects, string RawText);
