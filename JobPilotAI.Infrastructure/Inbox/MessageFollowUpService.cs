using JobPilotAI.Application.DTOs.Inbox;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;
using JobPilotAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using JobPilotAI.Application.Configuration;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed class MessageFollowUpService : IMessageFollowUpService
{
    private readonly JobPilotDbContext _db; private readonly int _defaultHours;
    public MessageFollowUpService(JobPilotDbContext db,IOptions<InboxSettings> settings){_db=db;_defaultHours=Math.Clamp(settings.Value.FollowUpDefaultHours,1,24*365);}
    public async Task<IReadOnlyList<FollowUpDto>> ListAsync(string userId,bool includeComplete,CancellationToken ct)
    {var q=_db.MessageFollowUps.AsNoTracking().Where(x=>x.UserId==userId);if(!includeComplete)q=q.Where(x=>x.State==FollowUpState.Pending||x.State==FollowUpState.Snoozed);return await q.OrderBy(x=>x.RemindAtUtc).Select(x=>new FollowUpDto(x.Id,x.ConversationId,x.JobApplicationId,x.Purpose,x.Note,x.RemindAtUtc,x.State)).ToListAsync(ct);}
    public async Task<FollowUpDto> CreateAsync(string userId,FollowUpRequestDto request,CancellationToken ct)
    {
        var conversation=await _db.Conversations.SingleOrDefaultAsync(x=>x.Id==request.ConversationId&&x.UserId==userId,ct)??throw new KeyNotFoundException("Conversation was not found.");
        if(request.JobApplicationId.HasValue&&!await OwnsApplicationAsync(userId,request.JobApplicationId.Value,ct))throw new KeyNotFoundException("Application was not found.");
        var purpose=string.IsNullOrWhiteSpace(request.Purpose)?"Follow up":request.Purpose.Trim();if(purpose.Length>200)throw new ArgumentException("Purpose cannot exceed 200 characters.");
        if((request.Note?.Length??0)>2000)throw new ArgumentException("Follow-up note cannot exceed 2,000 characters.");
        var date=request.RemindAtUtc==default?DateTime.UtcNow.AddHours(_defaultHours):request.RemindAtUtc.ToUniversalTime();if(date<=DateTime.UtcNow)throw new ArgumentException("Reminder time must be in the future.");
        var item=new MessageFollowUp{UserId=userId,ConversationId=conversation.Id,JobApplicationId=request.JobApplicationId??conversation.JobApplicationId,Purpose=purpose,Note=(request.Note??string.Empty).Trim(),RemindAtUtc=date,State=FollowUpState.Pending};_db.MessageFollowUps.Add(item);
        try{await _db.SaveChangesAsync(ct);}catch(DbUpdateException){throw new InvalidOperationException("An active follow-up with this purpose already exists for the conversation.");}return Map(item);
    }
    public async Task<FollowUpDto> UpdateAsync(string userId,int id,FollowUpRequestDto request,CancellationToken ct)
    {
        var item=await _db.MessageFollowUps.SingleOrDefaultAsync(x=>x.Id==id&&x.UserId==userId,ct)??throw new KeyNotFoundException("Follow-up was not found.");var conversation=await _db.Conversations.SingleOrDefaultAsync(x=>x.Id==request.ConversationId&&x.UserId==userId,ct)??throw new KeyNotFoundException("Conversation was not found.");if(request.JobApplicationId.HasValue&&!await OwnsApplicationAsync(userId,request.JobApplicationId.Value,ct))throw new KeyNotFoundException("Application was not found.");
        if((request.Note?.Length??0)>2000||(request.Purpose?.Length??0)>200)throw new ArgumentException("Follow-up purpose or note exceeds its maximum length.");item.ConversationId=conversation.Id;item.JobApplicationId=request.JobApplicationId??conversation.JobApplicationId;item.Purpose=string.IsNullOrWhiteSpace(request.Purpose)?item.Purpose:request.Purpose.Trim();item.Note=(request.Note??string.Empty).Trim();item.RemindAtUtc=request.RemindAtUtc.ToUniversalTime();if(item.RemindAtUtc<=DateTime.UtcNow)throw new ArgumentException("Reminder time must be in the future.");await _db.SaveChangesAsync(ct);return Map(item);
    }
    public async Task CompleteAsync(string userId,int id,CancellationToken ct){var x=await GetOwned(userId,id,ct);x.State=FollowUpState.Completed;x.CompletedAtUtc=DateTime.UtcNow;await _db.SaveChangesAsync(ct);}
    public async Task SnoozeAsync(string userId,int id,DateTime reminderUtc,CancellationToken ct){var x=await GetOwned(userId,id,ct);var date=reminderUtc.ToUniversalTime();if(date<=DateTime.UtcNow)throw new ArgumentException("Snooze time must be in the future.");x.State=FollowUpState.Snoozed;x.RemindAtUtc=date;await _db.SaveChangesAsync(ct);}
    public async Task DeleteAsync(string userId,int id,CancellationToken ct){var x=await GetOwned(userId,id,ct);x.State=FollowUpState.Cancelled;await _db.SaveChangesAsync(ct);}
    private async Task<MessageFollowUp> GetOwned(string userId,int id,CancellationToken ct)=>await _db.MessageFollowUps.SingleOrDefaultAsync(x=>x.Id==id&&x.UserId==userId,ct)??throw new KeyNotFoundException("Follow-up was not found.");
    private Task<bool> OwnsApplicationAsync(string userId,int id,CancellationToken ct)=>_db.JobApplications.AnyAsync(x=>x.Id==id&&x.CandidateProfile.UserId==userId,ct);
    private static FollowUpDto Map(MessageFollowUp x)=>new(x.Id,x.ConversationId,x.JobApplicationId,x.Purpose,x.Note,x.RemindAtUtc,x.State);
}
