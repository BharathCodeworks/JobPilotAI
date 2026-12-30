using JobPilotAI.Application.DTOs.Ai;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/ai")]
public sealed class AiController : ControllerBase
{
    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase)
    { "resume-analysis", "job-description-analysis", "matching-explanation", "resume-improvement", "resume-tailoring", "cover-letter", "interview-questions", "answer-evaluation", "skill-gap-analysis" };
    private readonly IAiService _ai;
    public AiController(IAiService ai) => _ai = ai;
    [HttpPost("{operation}")]
    public async Task<IActionResult> Execute(string operation, [FromBody] AiRequestDto request, CancellationToken cancellationToken)
    {
        if (!Supported.Contains(operation)) return BadRequest(new ProblemDetails { Title = "Unsupported AI operation", Status = 400 });
        return Ok(await _ai.ExecuteAsync(new AiRequestDto { Operation = operation, Content = request.Content, Context = request.Context }, cancellationToken));
    }
}
