using System.Security.Claims;
using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/candidates/{candidateId:int}/job-alerts")]
public sealed class JobAlertController : ControllerBase
{
    private readonly IJobAlertService _service;
    public JobAlertController(IJobAlertService service) => _service = service;
    [HttpGet] public async Task<IActionResult> List(int candidateId, CancellationToken ct) => Ok(await _service.ListAsync(UserId(), candidateId, ct));
    [HttpPost] public async Task<IActionResult> Create(int candidateId, [FromBody] JobAlertUpsertDto request, CancellationToken ct) => Ok(await _service.CreateAsync(UserId(), candidateId, request, ct));
    [HttpDelete("{alertId:int}")] public async Task<IActionResult> Deactivate(int candidateId, int alertId, CancellationToken ct) => await _service.DeactivateAsync(UserId(), candidateId, alertId, ct) ? NoContent() : NotFound();
    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
