using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Infrastructure.Jobs;

public sealed class JobAlertNotificationDispatcher
{
    private readonly IRepository<JobAlert> _alerts;
    private readonly IRepository<Job> _jobs;
    private readonly IRepository<Notification> _notifications;
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IRepository<JobApplication> _applications;
    private readonly ILogger<JobAlertNotificationDispatcher> _logger;
    public JobAlertNotificationDispatcher(IRepository<JobAlert> alerts, IRepository<Job> jobs, IRepository<Notification> notifications, IRepository<CandidateProfile> candidates, IRepository<JobApplication> applications, ILogger<JobAlertNotificationDispatcher> logger)
    { _alerts = alerts; _jobs = jobs; _notifications = notifications; _candidates = candidates; _applications = applications; _logger = logger; }

    public async Task DispatchAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var jobs = (await _jobs.GetAllAsync(job => job.IsActive && job.Status == JobStatus.Open && job.PostedAtUtc != null, cancellationToken)).ToArray();
        foreach (var alert in await _alerts.GetAllAsync(item => item.IsActive, cancellationToken))
        {
            var since = alert.LastCheckedAt ?? now.AddDays(-1);
            var candidate = await _candidates.GetByIdAsync(alert.CandidateProfileId, cancellationToken);
            if (candidate is null || candidate.IsDeleted || string.IsNullOrWhiteSpace(candidate.UserId)) continue;
            foreach (var job in jobs.Where(job => job.PostedAtUtc >= since && Matches(alert, job)))
            {
                var message = $"Job {job.Id} matches your alert: {job.JobTitle} at {job.CompanyName}.";
                if (await _notifications.ExistsAsync(item => item.CandidateProfileId == candidate.Id && item.NotificationType == "JobAlert" && item.Message == message, cancellationToken)) continue;
                await _notifications.AddAsync(new Notification { CandidateProfileId = candidate.Id, Title = "A job matches your alert", Message = message, NotificationType = "JobAlert" }, cancellationToken);
                await _notifications.SaveChangesAsync(cancellationToken);
            }
            alert.LastCheckedAt = now;
            _alerts.Update(alert);
            await _alerts.SaveChangesAsync(cancellationToken);
        }
        var reminderCutoff = now.AddDays(-7);
        foreach (var application in await _applications.GetAllAsync(item => item.ApplicationStatus == ApplicationStatus.Applied && item.AppliedAt != null && item.AppliedAt < reminderCutoff, cancellationToken))
        {
            var message = $"Application {application.Id} has been in Applied status for at least seven days.";
            if (await _notifications.ExistsAsync(item => item.CandidateProfileId == application.CandidateProfileId && item.NotificationType == "ApplicationReminder" && item.Message == message, cancellationToken)) continue;
            await _notifications.AddAsync(new Notification { CandidateProfileId = application.CandidateProfileId, Title = "Application follow-up reminder", Message = message, NotificationType = "ApplicationReminder" }, cancellationToken);
            await _notifications.SaveChangesAsync(cancellationToken);
        }
        _logger.LogInformation("Processed active job alerts for {AlertCount} alerts.", (await _alerts.GetAllAsync(item => item.IsActive, cancellationToken)).Count());
    }

    private static bool Matches(JobAlert alert, Job job) =>
        (string.IsNullOrWhiteSpace(alert.JobTitle) || job.JobTitle.Contains(alert.JobTitle, StringComparison.OrdinalIgnoreCase)) &&
        (string.IsNullOrWhiteSpace(alert.Location) || job.WorkMode == JobWorkMode.Remote || job.Location.Contains(alert.Location, StringComparison.OrdinalIgnoreCase)) &&
        (!alert.MinimumExperience.HasValue || job.ExperienceRequired.GetValueOrDefault() >= alert.MinimumExperience.Value) &&
        (!alert.MinimumSalary.HasValue || job.MaxSalary.GetValueOrDefault() >= alert.MinimumSalary.Value) &&
        (string.IsNullOrWhiteSpace(alert.RequiredSkills) || alert.RequiredSkills.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).All(skill => job.RequiredSkills.Contains(skill, StringComparison.OrdinalIgnoreCase) || job.PreferredSkills.Contains(skill, StringComparison.OrdinalIgnoreCase)));
}
