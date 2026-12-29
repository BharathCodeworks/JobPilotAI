
using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.Interfaces;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class CandidateController : ControllerBase
{
    private readonly ICandidateProfileService _candidateService;

    public CandidateController(
        ICandidateProfileService candidateService)
    {
        _candidateService = candidateService;
    }


    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _candidateService.GetPagedAsync(
            pageNumber, pageSize, CurrentUserId(), cancellationToken);

        return Ok(result);
    }


    // GET: api/Candidate/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
    {
        var candidate = await _candidateService.GetByIdAsync(id, CurrentUserId(), cancellationToken);

        if (candidate == null)
            return NotFound(new { message = "Candidate not found." });

        return Ok(candidate);
    }

    // POST: api/Candidate
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCandidateDto dto,
        CancellationToken cancellationToken = default)
    {
        var candidate = await _candidateService.CreateAsync(dto, CurrentUserId(), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = candidate.Id }, candidate);
    }

    // PUT: api/Candidate/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCandidateDto dto,
        CancellationToken cancellationToken = default)
    {
        var candidate = await _candidateService.UpdateAsync(id, dto, CurrentUserId(), cancellationToken);

        if (candidate == null)
            return NotFound(new { message = "Candidate not found." });

        return Ok(candidate);
    }

    // DELETE: api/Candidate/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await _candidateService.DeleteAsync(id, CurrentUserId(), cancellationToken);

        if (!deleted)
            return NotFound(new { message = "Candidate not found." });

        return NoContent();
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
