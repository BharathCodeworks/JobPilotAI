using JobPilotAI.Application.DTOs.Resumes;

namespace JobPilotAI.Application.Interfaces;

public interface IResumeService
{
    Task<ResumeDto> UploadAsync(string userId, int candidateId, string fileName, Stream content, long length, bool makeDefault, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ResumeDto>> ListAsync(string userId, int candidateId, CancellationToken cancellationToken = default);
    Task<ResumeDownload?> DownloadAsync(string userId, int candidateId, int resumeId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string userId, int candidateId, int resumeId, CancellationToken cancellationToken = default);
    Task<bool> SetDefaultAsync(string userId, int candidateId, int resumeId, CancellationToken cancellationToken = default);
}
