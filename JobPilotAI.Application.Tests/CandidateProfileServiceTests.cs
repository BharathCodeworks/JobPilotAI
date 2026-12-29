using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.Services;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Domain.Entities;
using System.Linq.Expressions;
using Xunit;

namespace JobPilotAI.Application.Tests;

public class CandidateProfileServiceTests
{
    [Fact]
    public async Task GetByIdAsync_MapsCandidateToResponse()
    {
        var repository = new StubCandidateRepository
        {
            Candidate = new CandidateProfile { Id = 7, FullName = "Avery Morgan", Email = "avery@example.com", UserId = "owner-1" }
        };
        var service = new CandidateProfileService(repository);

        var result = await service.GetByIdAsync(7, "owner-1");

        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Equal("Avery Morgan", result.FullName);
        Assert.Equal("avery@example.com", result.Email);
    }

    [Fact]
    public async Task GetByIdAsync_RejectsCandidateOwnedByAnotherUser()
    {
        var repository = new StubCandidateRepository
        {
            Candidate = new CandidateProfile { Id = 7, UserId = "owner-1" }
        };
        var service = new CandidateProfileService(repository);

        await Assert.ThrowsAsync<CandidateAccessDeniedException>(() => service.GetByIdAsync(7, "owner-2"));
    }

    private sealed class StubCandidateRepository : IRepository<CandidateProfile>
    {
        public CandidateProfile? Candidate { get; init; }
        public Task<CandidateProfile?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(Candidate);
        public Task<IEnumerable<CandidateProfile>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<CandidateProfile>>(Array.Empty<CandidateProfile>());
        public Task<IEnumerable<CandidateProfile>> GetAllAsync(Expression<Func<CandidateProfile, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<CandidateProfile>>(Array.Empty<CandidateProfile>());
        public Task AddAsync(CandidateProfile entity, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Update(CandidateProfile entity) { }
        public void Delete(CandidateProfile entity) { }
        public Task<bool> ExistsAsync(Expression<Func<CandidateProfile, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<(IEnumerable<CandidateProfile> Items, int TotalCount)> GetPagedAsync(int pageNumber, int pageSize, Expression<Func<CandidateProfile, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(((IEnumerable<CandidateProfile>)Array.Empty<CandidateProfile>(), 0));
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
