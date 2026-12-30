using System.Net;
using System.Net.Mail;
using System.Text;
using JobPilotAI.Application.Interfaces;

namespace JobPilotAI.Infrastructure.Identity;

public sealed class ConfiguredEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly string? _smtpHost;

    public ConfiguredEmailSender(IConfiguration configuration, IHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
        _smtpHost = configuration["Email:Smtp:Host"];
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_smtpHost) || _environment.IsDevelopment();

    public async Task SendPasswordResetAsync(string email, string resetUrl, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.IsNullOrWhiteSpace(_smtpHost))
        {
            var from = _configuration["Email:Smtp:From"] ?? throw new InvalidOperationException("Email:Smtp:From is required.");
            using var client = new SmtpClient(_smtpHost, _configuration.GetValue("Email:Smtp:Port", 587))
            {
                EnableSsl = _configuration.GetValue("Email:Smtp:EnableSsl", true),
                Credentials = new NetworkCredential(_configuration["Email:Smtp:Username"], _configuration["Email:Smtp:Password"])
            };
            using var message = new MailMessage(from, email, "Reset your JobPilotAI password",
                $"Use this one-time password reset link: {resetUrl}");
            await client.SendMailAsync(message, cancellationToken);
            return;
        }

        if (!_environment.IsDevelopment()) throw new InvalidOperationException("Email delivery is not configured.");
        var outbox = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JobPilotAI", "DevEmailOutbox");
        Directory.CreateDirectory(outbox);
        var content = $"To: {email}{Environment.NewLine}Subject: Reset your JobPilotAI password{Environment.NewLine}{Environment.NewLine}{resetUrl}";
        await File.WriteAllTextAsync(Path.Combine(outbox, $"{Guid.NewGuid():N}.eml"), content, Encoding.UTF8, cancellationToken);
    }
}
