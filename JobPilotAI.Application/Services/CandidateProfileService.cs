
using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.DTOs.Common;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Domain.Entities;

namespace JobPilotAI.Application.Services;

public class CandidateProfileService : ICandidateProfileService
{
    private readonly IRepository<CandidateProfile> _repository;

    public CandidateProfileService(
        IRepository<CandidateProfile> repository)
    {
        _repository = repository;
    }

    // Get candidate by ID
    public async Task<CandidateResponseDto?> GetByIdAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var candidate = await _repository.GetByIdAsync(id, cancellationToken);

        EnsureOwner(candidate, userId);

        return candidate == null
            ? null
            : MapToResponseDto(candidate);
    }

    // Get all candidates
    public async Task<IEnumerable<CandidateResponseDto>> GetAllAsync(string userId, CancellationToken cancellationToken = default)
    {
        var candidates = await _repository.GetAllAsync(candidate => candidate.UserId == userId, cancellationToken);

        return candidates.Select(MapToResponseDto).ToList();
    }

    // Create candidate
    public async Task<CandidateResponseDto> CreateAsync(
        CreateCandidateDto dto, string userId, CancellationToken cancellationToken = default)
    {
        if (await _repository.ExistsAsync(candidate => candidate.UserId == userId, cancellationToken))
            throw new InvalidOperationException("An account can have only one candidate profile.");

        // Check duplicate email
        var emailExists = await _repository.ExistsAsync(
            x => x.Email.ToLower() == dto.Email.ToLower(), cancellationToken);

        if (emailExists)
        {
            throw new InvalidOperationException(
                "A candidate with this email already exists.");
        }

        var candidate = new CandidateProfile
        {
            FullName = dto.FullName,
            Email = dto.Email,
            PhoneNumber = dto.PhoneNumber,
            CurrentLocation = dto.CurrentLocation,
            PreferredLocation = dto.PreferredLocation,
            ExpectedSalary = dto.ExpectedSalary,
            TotalExperienceYears = dto.TotalExperienceYears,
            CurrentJobTitle = dto.CurrentJobTitle,
            ProfessionalSummary = dto.ProfessionalSummary,
            IsActivelyLooking = true,
            UserId = userId
        };

        await _repository.AddAsync(candidate, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return MapToResponseDto(candidate);
    }

    // Update candidate
    public async Task<CandidateResponseDto?> UpdateAsync(
        int id, UpdateCandidateDto dto, string userId, CancellationToken cancellationToken = default)
    {
        var candidate = await _repository.GetByIdAsync(id, cancellationToken);

        if (candidate == null)
            return null;

        EnsureOwner(candidate, userId);

        // Check duplicate email excluding current candidate
        var emailExists = await _repository.ExistsAsync(
            x => x.Email.ToLower() == dto.Email.ToLower()
                 && x.Id != id, cancellationToken);

        if (emailExists)
        {
            throw new InvalidOperationException(
                "Another candidate is already using this email.");
        }

        candidate.FullName = dto.FullName;
        candidate.Email = dto.Email;
        candidate.PhoneNumber = dto.PhoneNumber;
        candidate.CurrentLocation = dto.CurrentLocation;
        candidate.PreferredLocation = dto.PreferredLocation;
        candidate.ExpectedSalary = dto.ExpectedSalary;
        candidate.TotalExperienceYears = dto.TotalExperienceYears;
        candidate.CurrentJobTitle = dto.CurrentJobTitle;
        candidate.ProfessionalSummary = dto.ProfessionalSummary;
        candidate.IsActivelyLooking = dto.IsActivelyLooking;
        _repository.Update(candidate);
        await _repository.SaveChangesAsync(cancellationToken);

        return MapToResponseDto(candidate);
    }

    // Delete candidate
    public async Task<bool> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var candidate = await _repository.GetByIdAsync(id, cancellationToken);

        if (candidate == null)
            return false;

        EnsureOwner(candidate, userId);

        _repository.Delete(candidate);
        await _repository.SaveChangesAsync(cancellationToken);

        return true;
    }

    // Entity to Response DTO mapping
    private static CandidateResponseDto MapToResponseDto(
        CandidateProfile candidate)
    {
        return new CandidateResponseDto
        {
            Id = candidate.Id,
            FullName = candidate.FullName,
            Email = candidate.Email,
            PhoneNumber = candidate.PhoneNumber,
            CurrentLocation = candidate.CurrentLocation,
            PreferredLocation = candidate.PreferredLocation,
            ExpectedSalary = candidate.ExpectedSalary,
            TotalExperienceYears = candidate.TotalExperienceYears,
            CurrentJobTitle = candidate.CurrentJobTitle,
            ProfessionalSummary = candidate.ProfessionalSummary,
            IsActivelyLooking = candidate.IsActivelyLooking
        };
    }



    public async Task<PagedResult<CandidateResponseDto>> GetPagedAsync(
        int pageNumber, int pageSize, string userId, CancellationToken cancellationToken = default)
    {
        // Validate pagination values
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await _repository.GetPagedAsync(
            pageNumber, pageSize, candidate => candidate.UserId == userId, cancellationToken);

        var candidates = result.Items
            .Select(MapToResponseDto)
            .ToList();

        return new PagedResult<CandidateResponseDto>
        {
            Items = candidates,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = result.TotalCount,
            TotalPages = (int)Math.Ceiling(
                result.TotalCount / (double)pageSize)
        };
    }

    private static void EnsureOwner(CandidateProfile? candidate, string userId)
    {
        if (candidate is not null && !string.Equals(candidate.UserId, userId, StringComparison.Ordinal))
            throw new CandidateAccessDeniedException();
    }

}
