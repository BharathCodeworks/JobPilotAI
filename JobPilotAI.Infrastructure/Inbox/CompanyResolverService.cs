using JobPilotAI.Domain.Entities;
using JobPilotAI.Application.Services;
using JobPilotAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed class CompanyResolverService(JobPilotDbContext db)
{
    public async Task<Company?> ResolveAsync(int? existingCompanyId,string senderAddress,string? explicitCompanyName,string messageText,CancellationToken ct)
    {
        if(existingCompanyId.HasValue){var existing=await db.Companies.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==existingCompanyId.Value,ct);if(existing is not null)return existing;}
        var domain=ExtractDomain(senderAddress);if(domain.Length>0){var companies=await db.Companies.AsNoTracking().Where(x=>x.VerifiedDomain!=null&&x.IsActive).ToListAsync(ct);var match=companies.FirstOrDefault(x=>CompanyVerification.VerifiedWebsiteDomain(x)==domain);if(match is not null)return match;}
        if(!string.IsNullOrWhiteSpace(explicitCompanyName)){var normalized=Normalize(explicitCompanyName);var named=await db.Companies.AsNoTracking().SingleOrDefaultAsync(x=>x.NormalizedName==normalized&&x.IsActive,ct);if(named is not null)return named;}
        if(string.IsNullOrWhiteSpace(messageText))return null;return (await db.Companies.AsNoTracking().Where(x=>x.IsActive).ToListAsync(ct)).Where(x=>x.Name.Length>2&&messageText.Contains(x.Name,StringComparison.OrdinalIgnoreCase)).OrderByDescending(x=>x.Name.Length).FirstOrDefault();
    }
    private static string ExtractDomain(string address){var at=address.LastIndexOf('@');return at<0?string.Empty:address[(at+1)..].Trim().TrimEnd('>',' ','.').ToLowerInvariant();}
    private static string Normalize(string value)=>string.Join(' ',value.Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
