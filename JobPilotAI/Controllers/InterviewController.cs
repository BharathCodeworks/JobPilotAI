using System.Security.Claims;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.DTOs.Workspace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/candidates/{candidateId:int}/interviews")]
public sealed class InterviewController : ControllerBase
{
    private readonly IInterviewService _service;
    public InterviewController(IInterviewService service) => _service = service;
    [HttpPost] public async Task<IActionResult> Create(int candidateId, [FromBody] InterviewSessionRequest request, CancellationToken ct) => Ok(await _service.CreateAsync(UserId(), candidateId, request, ct));
    [HttpGet] public async Task<IActionResult> List(int candidateId, CancellationToken ct) => Ok(await _service.ListAsync(UserId(), candidateId, ct));
    [HttpPost("{sessionId:int}/answers")] public async Task<IActionResult> AddAnswer(int candidateId, int sessionId, [FromBody] InterviewAnswerRequest request, CancellationToken ct) => Ok(await _service.AddAnswerAsync(UserId(), candidateId, sessionId, request, ct));
    [HttpPost("{sessionId:int}/answers/{answerId:int}/evaluate")] public async Task<IActionResult> EvaluateAnswer(int candidateId, int sessionId, int answerId, CancellationToken ct) => Ok(await _service.EvaluateAnswerAsync(UserId(), candidateId, sessionId, answerId, ct));
    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
