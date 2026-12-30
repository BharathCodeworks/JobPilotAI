using System.Security.Cryptography;
using JobPilotAI.Application.DTOs.Resumes;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;

namespace JobPilotAI.Application.Services;

public sealed class ResumeService : IResumeService
{
    private const long MaxFileSize = 10 * 1024 * 1024;
    private readonly IRepository<Resume> _resumes;
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IResumeStorage _storage;
    private readonly IResumeTextExtractor _extractor;

    public ResumeService(IRepository<Resume> resumes, IRepository<CandidateProfile> candidates, IResumeStorage storage, IResumeTextExtractor extractor)
    { _resumes = resumes; _candidates = candidates; _storage = storage; _extractor = extractor; }

    public async Task<ResumeDto> UploadAsync(string userId, int candidateId, string fileName, Stream content, long length, bool makeDefault, CancellationToken cancellationToken = default)
    {
        await EnsureOwnerAsync(userId, candidateId, cancellationToken);
        if (length <= 0 || length > MaxFileSize) throw new ResumeValidationException("Resume must be between 1 byte and 10 MB.");
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".pdf" or ".docx")) throw new ResumeValidationException("Only PDF and DOCX resumes are supported.");
        if (!content.CanSeek) throw new ResumeValidationException("The uploaded file stream must be seekable.");
        content.Position = 0;
        var signature = new byte[5];
        var read = await content.ReadAsync(signature, cancellationToken);
        content.Position = 0;
        var validSignature = extension == ".pdf"
            ? read >= 5 && signature[0] == '%' && signature[1] == 'P' && signature[2] == 'D' && signature[3] == 'F'
            : read == 4 && signature[0] == 'P' && signature[1] == 'K';
        if (!validSignature) throw new ResumeValidationException("The file contents do not match the selected resume type.");

        var extracted = await _extractor.ExtractAsync(content, extension, cancellationToken);
        if (string.IsNullOrWhiteSpace(extracted.RawText)) throw new ResumeValidationException("No readable text was found in this resume.");
        content.Position = 0;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(content, cancellationToken));
        if (await _resumes.ExistsAsync(resume => resume.CandidateProfileId == candidateId && resume.ContentHashSha256 == hash && !resume.IsDeleted, cancellationToken))
            throw new InvalidOperationException("This resume has already been uploaded.");
        content.Position = 0;
        var storageKey = await _storage.SaveAsync(content, cancellationToken);
        if (makeDefault) await ClearDefaultAsync(candidateId, cancellationToken);
        var resume = new Resume
        {
            CandidateProfileId = candidateId,
            FileName = Path.GetFileName(fileName),
            FilePath = storageKey,
            FileType = extension == ".pdf" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ContentHashSha256 = hash,
            ExtractedText = extracted.RawText,
            ExtractedStructuredDataJson = System.Text.Json.JsonSerializer.Serialize(extracted),
            IsDefault = makeDefault || !await _resumes.ExistsAsync(item => item.CandidateProfileId == candidateId && !item.IsDeleted && item.IsDefault, cancellationToken)
        };
        await _resumes.AddAsync(resume, cancellationToken);
        await _resumes.SaveChangesAsync(cancellationToken);
        return Map(resume);
    }

    public async Task<IReadOnlyList<ResumeDto>> ListAsync(string userId, int candidateId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnerAsync(userId, candidateId, cancellationToken);
        return (await _resumes.GetAllAsync(resume => resume.CandidateProfileId == candidateId && !resume.IsDeleted, cancellationToken))
            .OrderByDescending(resume => resume.IsDefault).ThenByDescending(resume => resume.CreatedAt).Select(Map).ToArray();
    }

    public async Task<ResumeDownload?> DownloadAsync(string userId, int candidateId, int resumeId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnerAsync(userId, candidateId, cancellationToken);
        var resume = await _resumes.GetByIdAsync(resumeId, cancellationToken);
        if (resume is null || resume.IsDeleted || resume.CandidateProfileId != candidateId) return null;
        var stream = await _storage.OpenReadAsync(resume.FilePath, cancellationToken);
        return new ResumeDownload(resume.FileName, resume.FileType, stream);
    }

    public async Task<bool> DeleteAsync(string userId, int candidateId, int resumeId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnerAsync(userId, candidateId, cancellationToken);
        var resume = await _resumes.GetByIdAsync(resumeId, cancellationToken);
        if (resume is null || resume.IsDeleted || resume.CandidateProfileId != candidateId) return false;
        resume.IsDeleted = true;
        resume.IsDefault = false;
        _resumes.Update(resume);
        await _resumes.SaveChangesAsync(cancellationToken);
        await _storage.DeleteAsync(resume.FilePath, cancellationToken);
        return true;
    }

    public async Task<bool> SetDefaultAsync(string userId, int candidateId, int resumeId, CancellationToken cancellationToken = default)
    {
        await EnsureOwnerAsync(userId, candidateId, cancellationToken);
        var selected = await _resumes.GetByIdAsync(resumeId, cancellationToken);
        if (selected is null || selected.IsDeleted || selected.CandidateProfileId != candidateId) return false;
        await ClearDefaultAsync(candidateId, cancellationToken, resumeId);
        selected.IsDefault = true;
        _resumes.Update(selected);
        await _resumes.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task ClearDefaultAsync(int candidateId, CancellationToken cancellationToken, int? exceptId = null)
    {
        foreach (var resume in await _resumes.GetAllAsync(item => item.CandidateProfileId == candidateId && item.IsDefault && !item.IsDeleted && item.Id != exceptId, cancellationToken))
        { resume.IsDefault = false; _resumes.Update(resume); }
    }

    private async Task EnsureOwnerAsync(string userId, int candidateId, CancellationToken cancellationToken)
    {
        var candidate = await _candidates.GetByIdAsync(candidateId, cancellationToken);
        if (candidate is null || candidate.IsDeleted) throw new KeyNotFoundException("Candidate profile not found.");
        if (!string.Equals(candidate.UserId, userId, StringComparison.Ordinal)) throw new CandidateAccessDeniedException();
    }

    private static ResumeDto Map(Resume resume)
    {
        var data = System.Text.Json.JsonSerializer.Deserialize<ResumeExtractedInfo>(resume.ExtractedStructuredDataJson)
            ?? new ResumeExtractedInfo(null, null, null, [], [], [], [], [], resume.ExtractedText);
        return new ResumeDto(resume.Id, resume.CandidateProfileId, resume.FileName, resume.FileType, resume.IsDefault, resume.IsTailored, resume.TailoredForJobTitle, DateTime.SpecifyKind(resume.CreatedAt, DateTimeKind.Utc),
            new ResumeExtractedInfoDto(data.Email, data.Phone, data.Summary, data.Experience, data.Education, data.Skills, data.Certifications, data.Projects, data.RawText));
    }
}

public sealed class ResumeValidationException : Exception
{
    public ResumeValidationException(string message) : base(message) { }
}
