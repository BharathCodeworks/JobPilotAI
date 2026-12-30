using System.Security.Claims;
using JobPilotAI.Application.DTOs.Inbox;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/integrations")]
public sealed class IntegrationController : ControllerBase
{
    private readonly IUnifiedInboxService _inbox;
    public IntegrationController(IUnifiedInboxService inbox)=>_inbox=inbox;
    [HttpGet] public IActionResult Providers()=>Ok(_inbox.GetProviderStatuses());
    [HttpGet("accounts")] public async Task<IActionResult> Accounts(CancellationToken ct)=>Ok(await _inbox.GetAccountsAsync(UserId(),ct));
    [HttpPost("gmail/connect")] public async Task<IActionResult> ConnectGmail(CancellationToken ct)=>Ok(await _inbox.BeginGmailConnectAsync(UserId(),ct));
    [HttpPost("whatsapp/connect")] public async Task<IActionResult> ConnectWhatsApp(CancellationToken ct)=>Ok(await _inbox.ConnectWhatsAppAsync(UserId(),ct));
    [AllowAnonymous, HttpGet("gmail/callback")] public async Task<IActionResult> GmailCallback([FromQuery]string code,[FromQuery]string state,CancellationToken ct){await _inbox.CompleteGmailConnectAsync(code,state,ct);return NoContent();}
    [HttpDelete("accounts/{id:int}")] public async Task<IActionResult> Disconnect(int id,CancellationToken ct){await _inbox.DisconnectAsync(UserId(),id,ct);return NoContent();}
    [HttpPost("accounts/{id:int}/sync")] public async Task<IActionResult> Sync(int id,CancellationToken ct){await _inbox.SyncAsync(UserId(),id,ct);return Accepted();}
    [HttpGet("accounts/{id:int}/status")] public async Task<IActionResult> Status(int id,CancellationToken ct){var a=(await _inbox.GetAccountsAsync(UserId(),ct)).SingleOrDefault(x=>x.Id==id);return a is null?NotFound():Ok(a);}
    private string UserId()=>User.FindFirstValue(ClaimTypes.NameIdentifier)??throw new InvalidOperationException("Authenticated user identifier is missing.");
}
