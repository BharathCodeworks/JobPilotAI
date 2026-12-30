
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

        if (candidate is null || candidate.IsDeleted)
            return null;

        EnsureOwner(candidate, userId);

        return candidate == null
            ? null
            : MapToResponseDto(candidate);
    }

    public async Task<CandidateResponseDto?> GetCurrentAsync(string userId, CancellationToken cancellationToken = default)
    {
        var candidate = (await _repository.GetAllAsync(
            item => item.UserId == userId && !item.IsDeleted, cancellationToken)).FirstOrDefault();
        return candidate is null ? null : MapToResponseDto(candidate);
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
            PreferredLocations = string.IsNullOrWhiteSpace(dto.PreferredLocations) ? dto.PreferredLocation : dto.PreferredLocations,
            ExpectedSalary = dto.ExpectedSalary,
            TotalExperienceYears = dto.TotalExperienceYears,
            CurrentJobTitle = dto.CurrentJobTitle,
            CurrentCompany = dto.CurrentCompany,
            ProfessionalSummary = dto.ProfessionalSummary,
            NoticePeriodDays = dto.NoticePeriodDays,
            EmploymentPreferences = dto.EmploymentPreferences,
            LinkedInUrl = dto.LinkedInUrl,
            GitHubUrl = dto.GitHubUrl,
            PortfolioUrl = dto.PortfolioUrl,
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

        if (candidate == null || candidate.IsDeleted)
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
        candidate.PreferredLocations = string.IsNullOrWhiteSpace(dto.PreferredLocations) ? dto.PreferredLocation : dto.PreferredLocations;
        candidate.ExpectedSalary = dto.ExpectedSalary;
        candidate.TotalExperienceYears = dto.TotalExperienceYears;
        candidate.CurrentJobTitle = dto.CurrentJobTitle;
        candidate.CurrentCompany = dto.CurrentCompany;
        candidate.ProfessionalSummary = dto.ProfessionalSummary;
        candidate.NoticePeriodDays = dto.NoticePeriodDays;
        candidate.EmploymentPreferences = dto.EmploymentPreferences;
        candidate.LinkedInUrl = dto.LinkedInUrl;
        candidate.GitHubUrl = dto.GitHubUrl;
        candidate.PortfolioUrl = dto.PortfolioUrl;
        candidate.IsActivelyLooking = dto.IsActivelyLooking;
        _repository.Update(candidate);
        await _repository.SaveChangesAsync(cancellationToken);

        return MapToResponseDto(candidate);
    }

    // Delete candidate
    public async Task<bool> DeleteAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var candidate = await _repository.GetByIdAsync(id, cancellationToken);

        if (candidate == null || candidate.IsDeleted)
            return false;

        EnsureOwner(candidate, userId);

        candidate.IsDeleted = true;
        candidate.DeletedAtUtc = DateTime.UtcNow;
        _repository.Update(candidate);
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
            IsActivelyLooking = candidate.IsActivelyLooking,
            PreferredLocations = candidate.PreferredLocations,
            CurrentCompany = candidate.CurrentCompany,
            NoticePeriodDays = candidate.NoticePeriodDays,
            EmploymentPreferences = candidate.EmploymentPreferences,
            LinkedInUrl = candidate.LinkedInUrl,
            GitHubUrl = candidate.GitHubUrl,
            PortfolioUrl = candidate.PortfolioUrl,
            ProfileCompletionPercent = CandidateProfileCompletionCalculator.Calculate(candidate)
        };
    }



    public async Task<PagedResult<CandidateResponseDto>> GetPagedAsync(
        int pageNumber, int pageSize, string userId, CancellationToken cancellationToken = default)
    {
        return await SearchAsync(new CandidateSearchRequestDto { PageNumber = pageNumber, PageSize = pageSize }, userId, cancellationToken);
    }

    public async Task<PagedResult<CandidateResponseDto>> SearchAsync(CandidateSearchRequestDto request, string userId, CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var search = request.Search?.Trim();
        var location = request.Location?.Trim();

        var result = await _repository.GetPagedAsync(pageNumber, pageSize, candidate =>
            candidate.UserId == userId && !candidate.IsDeleted
            && (string.IsNullOrEmpty(search) || candidate.FullName.Contains(search) || candidate.CurrentJobTitle.Contains(search) || candidate.CurrentCompany.Contains(search))
            && (string.IsNullOrEmpty(location) || candidate.CurrentLocation.Contains(location) || candidate.PreferredLocation.Contains(location) || candidate.PreferredLocations.Contains(location))
            && (!request.MinimumExperienceYears.HasValue || candidate.TotalExperienceYears >= request.MinimumExperienceYears.Value)
            && (!request.MaximumExperienceYears.HasValue || candidate.TotalExperienceYears <= request.MaximumExperienceYears.Value)
            && (!request.MinimumSalary.HasValue || candidate.ExpectedSalary >= request.MinimumSalary.Value)
            && (!request.MaximumSalary.HasValue || candidate.ExpectedSalary <= request.MaximumSalary.Value), cancellationToken);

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
