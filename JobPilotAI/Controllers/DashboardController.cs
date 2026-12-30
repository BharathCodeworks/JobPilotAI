using System.Security.Claims;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/candidates/{candidateId:int}/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _service;
    public DashboardController(IDashboardService service) => _service = service;
    [HttpGet] public async Task<IActionResult> Get(int candidateId, CancellationToken ct) => Ok(await _service.GetAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("The authenticated user identifier is missing."), candidateId, ct));
}
