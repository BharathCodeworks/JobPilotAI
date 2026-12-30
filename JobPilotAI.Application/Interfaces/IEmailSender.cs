namespace JobPilotAI.Application.Interfaces;

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendPasswordResetAsync(string email, string resetUrl, CancellationToken cancellationToken = default);
}
