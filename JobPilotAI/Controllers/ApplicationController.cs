using System.Security.Claims;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.DTOs.Workspace;
using JobPilotAI.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/candidates/{candidateId:int}/applications")]
public sealed class ApplicationController : ControllerBase
{
    private readonly IApplicationTrackingService _service;
    public ApplicationController(IApplicationTrackingService service) => _service = service;
    [HttpPost] public async Task<IActionResult> Create(int candidateId, [FromBody] ApplicationRequest request, CancellationToken ct) => CreatedAtAction(nameof(List), new { candidateId }, await _service.CreateAsync(UserId(), candidateId, request, ct));
    [HttpGet] public async Task<IActionResult> List(int candidateId, [FromQuery] ApplicationStatus? status, CancellationToken ct) => Ok(await _service.ListAsync(UserId(), candidateId, status, ct));
    [HttpPatch("{applicationId:int}/status")] public async Task<IActionResult> UpdateStatus(int candidateId, int applicationId, [FromBody] ApplicationStatusRequest request, CancellationToken ct) => Ok(await _service.UpdateStatusAsync(UserId(), candidateId, applicationId, request, ct));
    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
