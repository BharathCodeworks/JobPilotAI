using JobPilotAI.Application.Interfaces;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController,AllowAnonymous,Route("api/v1/webhooks/whatsapp")]
public sealed class WhatsAppWebhookController : ControllerBase
{
    private readonly IWhatsAppWebhookProcessor _processor;private readonly ILogger<WhatsAppWebhookController> _logger;
    public WhatsAppWebhookController(IWhatsAppWebhookProcessor processor,ILogger<WhatsAppWebhookController> logger){_processor=processor;_logger=logger;}
    [HttpGet] public async Task<IActionResult> Verify([FromQuery(Name="hub.mode")]string mode,[FromQuery(Name="hub.verify_token")]string token,[FromQuery(Name="hub.challenge")]string challenge,CancellationToken ct)
    {try{return Content(await _processor.VerifyChallengeAsync(mode,token,challenge,ct),"text/plain");}catch(JobPilotAI.Application.Exceptions.InvalidCredentialsException){return Unauthorized();}catch(InvalidOperationException){return StatusCode(503);}}
    [HttpPost,RequestSizeLimit(1024*1024)] public async Task<IActionResult> Receive(CancellationToken ct)
    {
        if(!_processor.IsConfigured)return StatusCode(503);using var reader=new StreamReader(Request.Body);var body=await reader.ReadToEndAsync(ct);var signature=Request.Headers["X-Hub-Signature-256"].ToString();if(!_processor.VerifySignature(signature,body)){_logger.LogWarning("Rejected WhatsApp webhook with invalid signature.");return Unauthorized();}
        try{await _processor.ProcessAsync(body,ct);return Ok();}catch(JsonException){return BadRequest();}
    }
}
