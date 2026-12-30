using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController]
[Route("api/v1/jobs")]
public sealed class JobController : ControllerBase
{
    private readonly IJobService _jobs;
    private readonly IJobIngestionService _ingestion;
    public JobController(IJobService jobs, IJobIngestionService ingestion) { _jobs = jobs; _ingestion = ingestion; }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] JobSearchRequestDto request, CancellationToken cancellationToken) =>
        Ok(await _jobs.SearchAsync(request, cancellationToken));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var result = await _jobs.GetByIdAsync(id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(JobUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _jobs.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, JobUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _jobs.UpdateAsync(id, request, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken) =>
        await _jobs.ArchiveAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("sources")]
    [Authorize(Roles = "Admin")]
    public IActionResult Sources() => Ok(_ingestion.GetSources());

    [HttpPost("sources/{provider}/ingest")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Ingest(string provider, CancellationToken cancellationToken) =>
        Ok(await _ingestion.RunAsync(provider, cancellationToken));

}
