using System.Security.Claims;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/candidates/{candidateId:int}/resumes")]
[Route("api/candidate/{candidateId:int}/resumes")]
public sealed class ResumeController : ControllerBase
{
    private readonly IResumeService _resumes;
    public ResumeController(IResumeService resumes) => _resumes = resumes;

    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Upload(int candidateId, IFormFile file, [FromQuery] bool makeDefault = false, CancellationToken cancellationToken = default)
    {
        if (file is null) return BadRequest(new { message = "A resume file is required." });
        await using var stream = file.OpenReadStream();
        var result = await _resumes.UploadAsync(CurrentUserId(), candidateId, file.FileName, stream, file.Length, makeDefault, cancellationToken);
        return Created($"{Request.Path}/{result.Id}", result);
    }

    [HttpGet]
    public async Task<IActionResult> List(int candidateId, CancellationToken cancellationToken) =>
        Ok(await _resumes.ListAsync(CurrentUserId(), candidateId, cancellationToken));

    [HttpGet("{resumeId:int}/download")]
    public async Task<IActionResult> Download(int candidateId, int resumeId, CancellationToken cancellationToken)
    {
        var result = await _resumes.DownloadAsync(CurrentUserId(), candidateId, resumeId, cancellationToken);
        return result is null ? NotFound() : File(result.Content, result.ContentType, result.FileName);
    }

    [HttpPut("{resumeId:int}/default")]
    public async Task<IActionResult> SetDefault(int candidateId, int resumeId, CancellationToken cancellationToken) =>
        await _resumes.SetDefaultAsync(CurrentUserId(), candidateId, resumeId, cancellationToken) ? NoContent() : NotFound();

    [HttpDelete("{resumeId:int}")]
    public async Task<IActionResult> Delete(int candidateId, int resumeId, CancellationToken cancellationToken) =>
        await _resumes.DeleteAsync(CurrentUserId(), candidateId, resumeId, cancellationToken) ? NoContent() : NotFound();

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
