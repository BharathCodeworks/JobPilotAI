
using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[Route("api/[controller]")]
[ApiController]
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
        [FromQuery] int pageSize = 10)
    {
        var result = await _candidateService.GetPagedAsync(
            pageNumber, pageSize);

        return Ok(result);
    }


    // GET: api/Candidate/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var candidate = await _candidateService.GetByIdAsync(id);

        if (candidate == null)
            return NotFound(new { message = "Candidate not found." });

        return Ok(candidate);
    }

    // POST: api/Candidate
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCandidateDto dto)
    {
        try
        {
            var candidate = await _candidateService.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = candidate.Id },
                candidate);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PUT: api/Candidate/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCandidateDto dto)
    {
        try
        {
            var candidate = await _candidateService.UpdateAsync(id, dto);

            if (candidate == null)
                return NotFound(new { message = "Candidate not found." });

            return Ok(candidate);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // DELETE: api/Candidate/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _candidateService.DeleteAsync(id);

        if (!deleted)
            return NotFound(new { message = "Candidate not found." });

        return NoContent();
    }
}
