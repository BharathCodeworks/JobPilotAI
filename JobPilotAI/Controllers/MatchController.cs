using System.Security.Claims;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController]
[Authorize]
public sealed class MatchController : ControllerBase
{
    private readonly IJobMatchingService _matching;
    public MatchController(IJobMatchingService matching) => _matching = matching;

    [HttpPost("api/v1/candidates/{candidateId:int}/matches/{jobId:int}")]
    public async Task<IActionResult> Match(int candidateId, int jobId, CancellationToken cancellationToken) =>
        Ok(await _matching.MatchAsync(CurrentUserId(), candidateId, jobId, cancellationToken));

    [HttpGet("api/v1/candidates/{candidateId:int}/matches/recommended")]
    public async Task<IActionResult> Recommendations(int candidateId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await _matching.GetRecommendationsAsync(CurrentUserId(), candidateId, pageNumber, pageSize, cancellationToken));

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
