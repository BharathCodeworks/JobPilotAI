using System.Security.Claims;
using JobPilotAI.Application.DTOs.Skills;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController]
public sealed class SkillController : ControllerBase
{
    private readonly ISkillService _skills;
    public SkillController(ISkillService skills) => _skills = skills;

    [HttpGet("api/v1/skills")]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] string? search, CancellationToken cancellationToken) =>
        Ok(await _skills.SearchAsync(search, cancellationToken));

    [HttpPost("api/v1/skills")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateMaster(SkillUpsertDto request, CancellationToken cancellationToken) =>
        Created("/api/v1/skills", await _skills.CreateMasterAsync(request, cancellationToken));

    [HttpPut("api/v1/skills/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateMaster(int id, SkillUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _skills.UpdateMasterAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpDelete("api/v1/skills/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateMaster(int id, CancellationToken cancellationToken) =>
        await _skills.DeactivateMasterAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("api/v1/candidates/{candidateId:int}/skills")]
    [Authorize]
    public async Task<IActionResult> GetCandidateSkills(int candidateId, CancellationToken cancellationToken) =>
        Ok(await _skills.GetCandidateSkillsAsync(CurrentUserId(), candidateId, cancellationToken));

    [HttpPost("api/v1/candidates/{candidateId:int}/skills")]
    [Authorize]
    public async Task<IActionResult> AddCandidateSkill(int candidateId, CandidateSkillRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _skills.AddCandidateSkillAsync(CurrentUserId(), candidateId, request, cancellationToken);
        return Created($"/api/v1/candidates/{candidateId}/skills/{result.Id}", result);
    }

    [HttpPut("api/v1/candidates/{candidateId:int}/skills/{linkId:int}")]
    [Authorize]
    public async Task<IActionResult> UpdateCandidateSkill(int candidateId, int linkId, CandidateSkillRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _skills.UpdateCandidateSkillAsync(CurrentUserId(), candidateId, linkId, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpDelete("api/v1/candidates/{candidateId:int}/skills/{linkId:int}")]
    [Authorize]
    public async Task<IActionResult> RemoveCandidateSkill(int candidateId, int linkId, CancellationToken cancellationToken) =>
        await _skills.RemoveCandidateSkillAsync(CurrentUserId(), candidateId, linkId, cancellationToken) ? NoContent() : NotFound();

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
