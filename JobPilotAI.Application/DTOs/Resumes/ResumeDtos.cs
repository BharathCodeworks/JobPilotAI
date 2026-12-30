using System.ComponentModel.DataAnnotations;

namespace JobPilotAI.Application.DTOs.Resumes;

public sealed record ResumeExtractedInfoDto(string? Email, string? Phone, string? Summary,
    IReadOnlyList<string> Experience, IReadOnlyList<string> Education, IReadOnlyList<string> Skills,
    IReadOnlyList<string> Certifications, IReadOnlyList<string> Projects, string RawText);

public sealed record ResumeDto(int Id, int CandidateProfileId, string FileName, string FileType,
    bool IsDefault, bool IsTailored, string? TailoredForJobTitle, DateTime CreatedAtUtc,
    ResumeExtractedInfoDto Extracted);

public sealed record ResumeDownload(string FileName, string ContentType, Stream Content);

public sealed class SetDefaultResumeDto
{
    [Range(1, int.MaxValue)] public int ResumeId { get; init; }
}
