using System.Text.RegularExpressions;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed record NaukriNotification(bool IsNaukri, MessageCategory Category, string? CompanyName, string? JobTitle, string Summary);
public sealed class NaukriEmailParser
{
    private readonly HashSet<string> _domains;
    public NaukriEmailParser(IEnumerable<string> verifiedDomains) => _domains = verifiedDomains.Select(NormalizeDomain).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
    public NaukriNotification Parse(string sender, string subject, string body)
    {
        var address = sender.Contains('<') ? sender[(sender.LastIndexOf('<') + 1)..].TrimEnd('>', ' ') : sender.Trim();
        var domain = address.LastIndexOf('@') is var at && at >= 0 ? NormalizeDomain(address[(at + 1)..]) : string.Empty;
        var verified = _domains.Contains(domain);
        var text = subject + "\n" + body;
        var evidence = Regex.IsMatch(text, @"\b(recruiter|employer|application|interview|viewed your profile|job alert|assessment|offer|selected|rejected|vacancy|position)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!verified || !evidence) return new(false, MessageCategory.General, null, null, string.Empty);
        var category = Regex.IsMatch(text, @"\b(interview|schedule an interview)\b", RegexOptions.IgnoreCase) ? MessageCategory.InterviewInvitation
            : Regex.IsMatch(text, @"\b(assessment|test|assignment)\b", RegexOptions.IgnoreCase) ? MessageCategory.Assessment
            : Regex.IsMatch(text, @"\b(offer|selected)\b", RegexOptions.IgnoreCase) ? MessageCategory.Offer
            : Regex.IsMatch(text, @"\b(rejected|regret to inform)\b", RegexOptions.IgnoreCase) ? MessageCategory.Rejection
            : Regex.IsMatch(text, @"\b(viewed your profile|application viewed)\b", RegexOptions.IgnoreCase) ? MessageCategory.ApplicationUpdate
            : Regex.IsMatch(text, @"\b(job alert|new jobs)\b", RegexOptions.IgnoreCase) ? MessageCategory.JobOpportunity
            : MessageCategory.RecruiterContact;
        var company = Match(text, @"(?im)^\s*(?:company|employer)\s*:\s*(?<v>[^\r\n]{2,200})");
        var job = Match(text, @"(?im)^\s*(?:job title|position|role)\s*:\s*(?<v>[^\r\n]{2,200})");
        var summary = string.Join(" ", (subject + " " + body).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(2));
        return new(true, category, company, job, summary.Length > 500 ? summary[..500] : summary);
    }
    private static string Match(string input, string pattern) => Regex.Match(input, pattern).Groups["v"].Value.Trim();
    private static string NormalizeDomain(string value) => value.Trim().TrimStart('@').TrimEnd('.').ToLowerInvariant();
}
