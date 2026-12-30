using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController]
[Route("api/v1/companies")]
public sealed class CompanyController : ControllerBase
{
    private readonly IJobService _jobs;
    public CompanyController(IJobService jobs) => _jobs = jobs;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] string? search, CancellationToken cancellationToken) =>
        Ok(await _jobs.GetCompaniesAsync(search, cancellationToken));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CompanyUpsertDto request, CancellationToken cancellationToken) =>
        Created("/api/v1/companies", await _jobs.CreateCompanyAsync(request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken) =>
        await _jobs.DeactivateCompanyAsync(id, cancellationToken) ? NoContent() : NotFound();
}
