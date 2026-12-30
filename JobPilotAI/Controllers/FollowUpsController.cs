using System.Security.Claims;
using JobPilotAI.Application.DTOs.Inbox;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController,Authorize,Route("api/v1/followups")]
public sealed class FollowUpsController : ControllerBase
{
    private readonly IMessageFollowUpService _service;public FollowUpsController(IMessageFollowUpService service)=>_service=service;
    [HttpGet] public async Task<IActionResult> List([FromQuery]bool includeComplete=false,CancellationToken ct=default)=>Ok(await _service.ListAsync(UserId(),includeComplete,ct));
    [HttpPost] public async Task<IActionResult> Create(FollowUpRequestDto request,CancellationToken ct)=>CreatedAtAction(nameof(List),new{},await _service.CreateAsync(UserId(),request,ct));
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id,FollowUpRequestDto request,CancellationToken ct)=>Ok(await _service.UpdateAsync(UserId(),id,request,ct));
    [HttpPut("{id:int}/complete")] public async Task<IActionResult> Complete(int id,CancellationToken ct){await _service.CompleteAsync(UserId(),id,ct);return NoContent();}
    [HttpPut("{id:int}/snooze")] public async Task<IActionResult> Snooze(int id,FollowUpSnoozeDto request,CancellationToken ct){await _service.SnoozeAsync(UserId(),id,request.RemindAtUtc,ct);return NoContent();}
    [HttpDelete("{id:int}")] public async Task<IActionResult> Cancel(int id,CancellationToken ct){await _service.DeleteAsync(UserId(),id,ct);return NoContent();}
    private string UserId()=>User.FindFirstValue(ClaimTypes.NameIdentifier)??throw new InvalidOperationException("Authenticated user identifier is missing.");
}
