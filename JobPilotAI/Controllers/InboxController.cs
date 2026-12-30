using System.Security.Claims;
using JobPilotAI.Application.DTOs.Inbox;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController, Authorize, Route("api/v1/inbox")]
public sealed class InboxController : ControllerBase
{
    private readonly IUnifiedInboxService _inbox;
    public InboxController(IUnifiedInboxService inbox)=>_inbox=inbox;
    [HttpGet] public async Task<IActionResult> List([FromQuery]InboxQueryDto query,CancellationToken ct)=>Ok(await _inbox.ListAsync(UserId(),query,ct));
    [HttpGet("search")] public async Task<IActionResult> Search([FromQuery]InboxQueryDto query,CancellationToken ct)=>Ok(await _inbox.ListAsync(UserId(),query,ct));
    [HttpGet("conversations")] public async Task<IActionResult> Conversations([FromQuery]InboxQueryDto query,CancellationToken ct)=>Ok(await _inbox.ListConversationsAsync(UserId(),query,ct));
    [HttpGet("conversations/{id:int}")] public async Task<IActionResult> Conversation(int id,CancellationToken ct){var x=await _inbox.GetConversationAsync(UserId(),id,ct);return x is null?NotFound():Ok(x);}
    [HttpGet("{messageId:int}")] public async Task<IActionResult> Message(int messageId,CancellationToken ct){var x=await _inbox.GetMessageAsync(UserId(),messageId,ct);return x is null?NotFound():Ok(x);}
    [HttpGet("{messageId:int}/attachments/{attachmentId:int}/download")] public async Task<IActionResult> DownloadAttachment(int messageId,int attachmentId,CancellationToken ct){var x=await _inbox.DownloadAttachmentAsync(UserId(),messageId,attachmentId,ct);return x is null?NotFound():File(x.Bytes,x.ContentType,x.FileName);}
    [HttpPut("{messageId:int}/read")] public async Task<IActionResult> Read(int messageId,CancellationToken ct){await _inbox.SetMessageFlagAsync(UserId(),messageId,"read",true,ct);return NoContent();}
    [HttpPut("{messageId:int}/unread")] public async Task<IActionResult> Unread(int messageId,CancellationToken ct){await _inbox.SetMessageFlagAsync(UserId(),messageId,"read",false,ct);return NoContent();}
    [HttpPut("{messageId:int}/star")] public async Task<IActionResult> Star(int messageId,CancellationToken ct){await _inbox.SetMessageFlagAsync(UserId(),messageId,"star",true,ct);return NoContent();}
    [HttpDelete("{messageId:int}/star")] public async Task<IActionResult> Unstar(int messageId,CancellationToken ct){await _inbox.SetMessageFlagAsync(UserId(),messageId,"star",false,ct);return NoContent();}
    [HttpPut("{messageId:int}/archive")] public async Task<IActionResult> Archive(int messageId,CancellationToken ct){await _inbox.SetMessageFlagAsync(UserId(),messageId,"archive",true,ct);return NoContent();}
    [HttpDelete("{messageId:int}/archive")] public async Task<IActionResult> Unarchive(int messageId,CancellationToken ct){await _inbox.SetMessageFlagAsync(UserId(),messageId,"archive",false,ct);return NoContent();}
    [HttpPost("conversations/{id:int}/reply")] public async Task<IActionResult> Reply(int id,ReplyRequestDto request,CancellationToken ct)=>Ok(await _inbox.ReplyAsync(UserId(),id,request.BodyText,ct));
    [HttpPut("conversations/{id:int}/application")] public async Task<IActionResult> Associate(int id,ApplicationAssociationRequestDto request,CancellationToken ct){await _inbox.AssociateApplicationAsync(UserId(),id,request.JobApplicationId,ct);return NoContent();}
    [HttpPut("conversations/{id:int}/company")] public async Task<IActionResult> AssociateCompany(int id,CompanyAssociationRequestDto request,CancellationToken ct){await _inbox.AssociateCompanyAsync(UserId(),id,request.CompanyId,ct);return NoContent();}
    [HttpGet("conversations/{id:int}/summary")] public async Task<IActionResult> Summary(int id,CancellationToken ct)=>Ok(new{summary=await _inbox.SummarizeAsync(UserId(),id,ct)});
    [HttpPost("{messageId:int}/analyze")] public async Task<IActionResult> Analyze(int messageId,CancellationToken ct)=>Ok(await _inbox.AnalyzeAsync(UserId(),messageId,ct));
    [HttpPost("{messageId:int}/suggest-reply")] public async Task<IActionResult> SuggestReply(int messageId,CancellationToken ct)=>Ok(new{suggestedReply=await _inbox.SuggestReplyAsync(UserId(),messageId,ct)});
    private string UserId()=>User.FindFirstValue(ClaimTypes.NameIdentifier)??throw new InvalidOperationException("Authenticated user identifier is missing.");
}
