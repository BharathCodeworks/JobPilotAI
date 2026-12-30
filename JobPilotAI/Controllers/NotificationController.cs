using System.Security.Claims;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/candidates/{candidateId:int}/notifications")]
public sealed class NotificationController : ControllerBase
{
    private readonly INotificationService _service;
    public NotificationController(INotificationService service) => _service = service;
    [HttpGet] public async Task<IActionResult> List(int candidateId, [FromQuery] bool unreadOnly = false, CancellationToken ct = default) => Ok(await _service.ListAsync(UserId(), candidateId, unreadOnly, ct));
    [HttpGet("unread-count")] public async Task<IActionResult> UnreadCount(int candidateId, CancellationToken ct) => Ok(new { count = await _service.GetUnreadCountAsync(UserId(), candidateId, ct) });
    [HttpPut("{notificationId:int}/read")] public async Task<IActionResult> MarkRead(int candidateId, int notificationId, CancellationToken ct) => await _service.MarkReadAsync(UserId(), candidateId, notificationId, ct) ? NoContent() : NotFound();
    [HttpPut("read-all")] public async Task<IActionResult> MarkAllRead(int candidateId, CancellationToken ct) => Ok(new { updated = await _service.MarkAllReadAsync(UserId(), candidateId, ct) });
    private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("The authenticated user identifier is missing.");
}
