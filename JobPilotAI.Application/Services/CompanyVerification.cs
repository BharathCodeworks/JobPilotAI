using System.Net;
using JobPilotAI.Domain.Entities;

namespace JobPilotAI.Application.Services;

public static class CompanyVerification
{
    public static string? VerifiedWebsiteDomain(Company company)
    {
        if (string.IsNullOrWhiteSpace(company.VerifiedDomain)) return null;
        var websiteHost = HttpsHost(company.Website);
        var verifiedHost = NormalizeDomain(company.VerifiedDomain);
        return websiteHost is not null && string.Equals(websiteHost, verifiedHost, StringComparison.OrdinalIgnoreCase)
            ? websiteHost
            : null;
    }

    public static bool HasVerifiedLogo(Company company)
    {
        if (company.LogoVerifiedAtUtc is null) return false;
        var websiteHost = HttpsHost(company.Website);
        return websiteHost is not null
            && string.Equals(HttpsHost(company.LogoUrl), websiteHost, StringComparison.OrdinalIgnoreCase)
            && string.Equals(HttpsHost(company.LogoSource), websiteHost, StringComparison.OrdinalIgnoreCase);
    }

    public static string? HttpsHost(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || IPAddress.TryParse(uri.Host, out _)
            || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return null;
        return uri.IdnHost.TrimEnd('.').ToLowerInvariant();
    }

    public static string? NormalizeDomain(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var candidate = value.Trim().TrimStart('@');
        if (!candidate.Contains("://", StringComparison.Ordinal)) candidate = "https://" + candidate;
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) || !string.IsNullOrEmpty(uri.UserInfo)) return null;
        return uri.IdnHost.TrimEnd('.').ToLowerInvariant();
    }
}
