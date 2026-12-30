using JobPilotAI.Application.Configuration;
using JobPilotAI.Application.DTOs.Inbox;
using JobPilotAI.Domain.Enums;
using Microsoft.Extensions.Options;

namespace JobPilotAI.Infrastructure.Inbox;

public sealed class LinkedInProviderAdapter(IOptions<InboxSettings> settings)
{
    public ProviderStatusDto GetStatus()
    {
        var configured=!string.IsNullOrWhiteSpace(settings.Value.LinkedIn.ClientId)&&!string.IsNullOrWhiteSpace(settings.Value.LinkedIn.ClientSecret);
        var approved=settings.Value.LinkedIn.MessagingApproved&&settings.Value.LinkedIn.ApprovedScopes.Contains("w_member_social");
        var reason=approved?"Configured scopes are not sufficient to establish a LinkedIn inbox connection; no approved messaging API client is implemented.":"LinkedIn messaging is unavailable to ordinary applications without LinkedIn product approval.";
        return new(MessageProvider.LinkedIn,ConnectedAccountState.Unavailable,false,configured?"LinkedIn credentials are configured, but inbox messaging remains unavailable.":"LinkedIn inbox credentials and messaging permission are unavailable.",[new("Messaging sync",false,"No authorized LinkedIn messaging API capability is active.",reason)]);
    }
}
