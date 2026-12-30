using JobPilotAI.Domain.Entities;
using JobPilotAI.Application.Services;
using JobPilotAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed record ApplicationMatch(int JobApplicationId,int JobId,int? CompanyId,decimal Confidence,string Reason);
public sealed class MessageApplicationMatcherService(JobPilotDbContext db)
{
    public async Task<ApplicationMatch?> MatchAsync(string userId,int? companyId,string senderAddress,string subject,string body,CancellationToken ct)
    {
        var candidateId=await db.CandidateProfiles.Where(x=>x.UserId==userId&&!x.IsDeleted).Select(x=>(int?)x.Id).SingleOrDefaultAsync(ct);if(!candidateId.HasValue)return null;
        var applications=await db.JobApplications.AsNoTracking().Where(x=>x.CandidateProfileId==candidateId.Value).Include(x=>x.Job).ThenInclude(x=>x.Company).ToListAsync(ct);if(applications.Count==0)return null;
        var sender=senderAddress.Trim().ToLowerInvariant();var text=subject+" "+body;var knownContact=await db.RecruiterContacts.AsNoTracking().AnyAsync(x=>x.UserId==userId&&x.Email.ToLower()==sender,ct);
        var ranked=applications.Select(app=>{var job=app.Job;var company=job.Company;var companyMatched=company is not null&&((companyId.HasValue&&companyId==company.Id)||text.Contains(company.Name,StringComparison.OrdinalIgnoreCase));var titleMatched=job.JobTitle.Length>2&&text.Contains(job.JobTitle,StringComparison.OrdinalIgnoreCase);var domain=company is null?null:CompanyVerification.VerifiedWebsiteDomain(company);var senderDomain=sender.Contains('@')?sender[(sender.LastIndexOf('@')+1)..]:"";var domainMatched=domain is not null&&domain.Equals(senderDomain,StringComparison.OrdinalIgnoreCase);var score=knownContact&&companyMatched?.95m:domainMatched&&titleMatched?.93m:companyMatched&&titleMatched?.9m:domainMatched&&companyMatched?.85m:0m;var reason=knownContact&&companyMatched?"Known recruiter and company match":domainMatched&&titleMatched?"Verified company domain and job title match":companyMatched&&titleMatched?"Company and job title match":"Verified company evidence";return(app,score,reason);}).Where(x=>x.score>=.85m).OrderByDescending(x=>x.score).ThenBy(x=>x.app.Id).ToArray();
        if(ranked.Length==0||ranked.Length>1&&ranked[0].score==ranked[1].score)return null;var match=ranked[0];return new(match.app.Id,match.app.JobId,match.app.Job.CompanyId,match.score,match.reason);
    }
}
