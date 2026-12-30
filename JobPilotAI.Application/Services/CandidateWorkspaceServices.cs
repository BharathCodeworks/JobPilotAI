using JobPilotAI.Application.DTOs.Candidate;
using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.DTOs.Workspace;
using JobPilotAI.Application.DTOs.Ai;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;
using JobPilotAI.Domain.Entities;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Application.Services;

internal static class WorkspaceGuard
{
    public static async Task<CandidateProfile> CandidateAsync(IRepository<CandidateProfile> repository, string userId, int candidateId, CancellationToken ct)
    {
        var candidate = await repository.GetByIdAsync(candidateId, ct);
        if (candidate is null || candidate.IsDeleted) throw new KeyNotFoundException("Candidate profile was not found.");
        if (!string.Equals(candidate.UserId, userId, StringComparison.Ordinal)) throw new CandidateAccessDeniedException();
        return candidate;
    }
}

public sealed class ApplicationTrackingService : IApplicationTrackingService
{
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IRepository<Job> _jobs;
    private readonly IRepository<JobApplication> _applications;
    private readonly IRepository<ApplicationStatusHistory> _history;
    private readonly IRepository<Resume> _resumes;
    public ApplicationTrackingService(IRepository<CandidateProfile> candidates, IRepository<Job> jobs, IRepository<JobApplication> applications, IRepository<ApplicationStatusHistory> history, IRepository<Resume> resumes)
    { _candidates = candidates; _jobs = jobs; _applications = applications; _history = history; _resumes = resumes; }

    public async Task<ApplicationResponse> CreateAsync(string userId, int candidateId, ApplicationRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Status)) throw new ArgumentOutOfRangeException(nameof(request), "Application status is invalid.");
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var job = await _jobs.GetByIdAsync(request.JobId, cancellationToken) ?? throw new KeyNotFoundException("Job was not found.");
        if (await _applications.ExistsAsync(item => item.CandidateProfileId == candidateId && item.JobId == request.JobId, cancellationToken)) throw new InvalidOperationException("An application already exists for this job.");
        if (request.ResumeId.HasValue)
        {
            var resume = await _resumes.GetByIdAsync(request.ResumeId.Value, cancellationToken);
            if (resume is null || resume.CandidateProfileId != candidateId) throw new CandidateAccessDeniedException();
        }
        var now = DateTime.UtcNow;
        var item = new JobApplication { CandidateProfileId = candidateId, JobId = job.Id, ApplicationStatus = request.Status, AppliedAt = request.Status == ApplicationStatus.Saved ? null : now, Source = string.IsNullOrWhiteSpace(request.Source) ? "Platform" : request.Source.Trim(), ResumeId = request.ResumeId, Notes = request.Notes?.Trim() };
        item.StatusHistory.Add(new ApplicationStatusHistory { Status = item.ApplicationStatus, ChangedAtUtc = now, Note = "Application created." });
        await _applications.AddAsync(item, cancellationToken);
        await _applications.SaveChangesAsync(cancellationToken);
        return await MapAsync(item, job, cancellationToken);
    }

    public async Task<IReadOnlyList<ApplicationResponse>> ListAsync(string userId, int candidateId, ApplicationStatus? status, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var apps = await _applications.GetAllAsync(item => item.CandidateProfileId == candidateId && (!status.HasValue || item.ApplicationStatus == status), cancellationToken);
        var rows = new List<ApplicationResponse>();
        foreach (var app in apps.OrderByDescending(item => item.AppliedAt ?? item.CreatedAt))
        {
            var job = await _jobs.GetByIdAsync(app.JobId, cancellationToken);
            if (job is not null) rows.Add(await MapAsync(app, job, cancellationToken));
        }
        return rows;
    }

    public async Task<ApplicationResponse> UpdateStatusAsync(string userId, int candidateId, int applicationId, ApplicationStatusRequest request, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var app = await _applications.GetByIdAsync(applicationId, cancellationToken);
        if (app is null || app.CandidateProfileId != candidateId) throw new KeyNotFoundException("Application was not found.");
        if (!Enum.IsDefined(request.Status)) throw new ArgumentOutOfRangeException(nameof(request), "Application status is invalid.");
        app.ApplicationStatus = request.Status;
        if (request.Status is not ApplicationStatus.Saved && app.AppliedAt is null) app.AppliedAt = DateTime.UtcNow;
        if (request.Notes is not null) app.Notes = request.Notes.Trim();
        app.StatusHistory.Add(new ApplicationStatusHistory { Status = request.Status, ChangedAtUtc = DateTime.UtcNow, Note = request.Note?.Trim() });
        _applications.Update(app);
        await _applications.SaveChangesAsync(cancellationToken);
        var job = await _jobs.GetByIdAsync(app.JobId, cancellationToken) ?? throw new KeyNotFoundException("Job was not found.");
        return await MapAsync(app, job, cancellationToken);
    }

    private async Task<ApplicationResponse> MapAsync(JobApplication app, Job job, CancellationToken ct)
    {
        var history = await _history.GetAllAsync(item => item.JobApplicationId == app.Id, ct);
        return new ApplicationResponse(app.Id, job.Id, job.JobTitle, app.ApplicationStatus, app.AppliedAt, app.Source, app.ResumeId, app.Notes, history.OrderBy(item => item.ChangedAtUtc).Select(item => new ApplicationHistoryResponse(item.Status, item.Note, item.ChangedAtUtc)).ToArray());
    }
}

public sealed class NotificationService : INotificationService
{
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IRepository<Notification> _notifications;
    public NotificationService(IRepository<CandidateProfile> candidates, IRepository<Notification> notifications) { _candidates = candidates; _notifications = notifications; }
    public async Task<IReadOnlyList<NotificationResponse>> ListAsync(string userId, int candidateId, bool unreadOnly, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var items = await _notifications.GetAllAsync(n => n.CandidateProfileId == candidateId && (!unreadOnly || !n.IsRead), cancellationToken);
        return items.OrderByDescending(n => n.CreatedAt).Select(Map).ToArray();
    }
    public async Task<int> GetUnreadCountAsync(string userId, int candidateId, CancellationToken cancellationToken = default)
    { await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken); var items = await _notifications.GetAllAsync(n => n.CandidateProfileId == candidateId && !n.IsRead, cancellationToken); return items.Count(); }
    public async Task<bool> MarkReadAsync(string userId, int candidateId, int notificationId, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var item = await _notifications.GetByIdAsync(notificationId, cancellationToken);
        if (item is null || item.CandidateProfileId != candidateId) return false;
        if (!item.IsRead) { item.IsRead = true; item.ReadAt = DateTime.UtcNow; _notifications.Update(item); await _notifications.SaveChangesAsync(cancellationToken); }
        return true;
    }
    public async Task<int> MarkAllReadAsync(string userId, int candidateId, CancellationToken cancellationToken = default)
    { await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken); var items = await _notifications.GetAllAsync(n => n.CandidateProfileId == candidateId && !n.IsRead, cancellationToken); var count = 0; foreach (var item in items) { item.IsRead = true; item.ReadAt = DateTime.UtcNow; _notifications.Update(item); count++; } if (count > 0) await _notifications.SaveChangesAsync(cancellationToken); return count; }
    private static NotificationResponse Map(Notification n) => new(n.Id, n.Title, n.Message, n.NotificationType, n.IsRead, n.CreatedAt);
}

public sealed class DashboardService : IDashboardService
{
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IRepository<JobApplication> _applications;
    private readonly IRepository<InterviewSession> _sessions;
    private readonly IRepository<Notification> _notifications;
    private readonly IApplicationTrackingService _tracking;
    private readonly IJobMatchingService _matching;
    public DashboardService(IRepository<CandidateProfile> candidates, IRepository<JobApplication> applications, IRepository<InterviewSession> sessions, IRepository<Notification> notifications, IApplicationTrackingService tracking, IJobMatchingService matching)
    { _candidates = candidates; _applications = applications; _sessions = sessions; _notifications = notifications; _tracking = tracking; _matching = matching; }
    public async Task<DashboardResponse> GetAsync(string userId, int candidateId, CancellationToken cancellationToken = default)
    {
        var candidate = await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var apps = (await _applications.GetAllAsync(a => a.CandidateProfileId == candidateId, cancellationToken)).ToArray();
        var sessions = await _sessions.GetAllAsync(s => s.CandidateProfileId == candidateId, cancellationToken);
        var notices = await _notifications.GetAllAsync(n => n.CandidateProfileId == candidateId && !n.IsRead, cancellationToken);
        var recent = await _tracking.ListAsync(userId, candidateId, null, cancellationToken);
        var recommendations = await _matching.GetRecommendationsAsync(userId, candidateId, 1, 5, cancellationToken);
        var gaps = recommendations.Items.SelectMany(item => item.MissingRequiredSkills).Distinct(StringComparer.OrdinalIgnoreCase).Take(25).ToArray();
        return new DashboardResponse(apps.Count(a => a.ApplicationStatus == ApplicationStatus.Saved), apps.Length, apps.GroupBy(a => a.ApplicationStatus.ToString()).ToDictionary(g => g.Key, g => g.Count()), sessions.Count(), apps.Count(a => a.ApplicationStatus is ApplicationStatus.Offer or ApplicationStatus.Selected), CandidateProfileCompletionCalculator.Calculate(candidate), recent.Take(5).ToArray(), recommendations.Items.ToArray(), gaps, notices.Count());
    }
}

public sealed class InterviewService : IInterviewService
{
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IRepository<Job> _jobs;
    private readonly IRepository<InterviewSession> _sessions;
    private readonly IRepository<InterviewAnswer> _answers;
    private readonly IAiService _ai;
    public InterviewService(IRepository<CandidateProfile> candidates, IRepository<Job> jobs, IRepository<InterviewSession> sessions, IRepository<InterviewAnswer> answers, IAiService ai)
    { _candidates = candidates; _jobs = jobs; _sessions = sessions; _answers = answers; _ai = ai; }
    public async Task<InterviewSessionResponse> CreateAsync(string userId, int candidateId, InterviewSessionRequest request, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        if (request.JobId.HasValue && await _jobs.GetByIdAsync(request.JobId.Value, cancellationToken) is null) throw new KeyNotFoundException("Job was not found.");
        var item = new InterviewSession { CandidateProfileId = candidateId, JobId = request.JobId, Title = request.Title.Trim(), InterviewType = request.InterviewType.Trim(), StartedAtUtc = DateTime.UtcNow };
        await _sessions.AddAsync(item, cancellationToken); await _sessions.SaveChangesAsync(cancellationToken); return new InterviewSessionResponse(item.Id, item.JobId, item.Title, item.InterviewType, item.StartedAtUtc, []);
    }
    public async Task<IReadOnlyList<InterviewSessionResponse>> ListAsync(string userId, int candidateId, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var items = await _sessions.GetAllAsync(s => s.CandidateProfileId == candidateId, cancellationToken);
        var output = new List<InterviewSessionResponse>(); foreach (var item in items.OrderByDescending(s => s.StartedAtUtc)) output.Add(await MapAsync(item, cancellationToken)); return output;
    }
    public async Task<InterviewSessionResponse> AddAnswerAsync(string userId, int candidateId, int sessionId, InterviewAnswerRequest request, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var session = await _sessions.GetByIdAsync(sessionId, cancellationToken);
        if (session is null || session.CandidateProfileId != candidateId) throw new KeyNotFoundException("Interview session was not found.");
        await _answers.AddAsync(new InterviewAnswer { InterviewSessionId = sessionId, Question = request.Question.Trim(), Answer = request.Answer.Trim() }, cancellationToken); await _answers.SaveChangesAsync(cancellationToken); return await MapAsync(session, cancellationToken);
    }
    public async Task<InterviewAnswerResponse> EvaluateAnswerAsync(string userId, int candidateId, int sessionId, int answerId, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var session = await _sessions.GetByIdAsync(sessionId, cancellationToken);
        if (session is null || session.CandidateProfileId != candidateId) throw new KeyNotFoundException("Interview session was not found.");
        var answer = await _answers.GetByIdAsync(answerId, cancellationToken);
        if (answer is null || answer.InterviewSessionId != sessionId) throw new KeyNotFoundException("Interview answer was not found.");
        var evaluation = await _ai.ExecuteAsync(new AiRequestDto { Operation = "answer-evaluation", Content = answer.Answer, Context = answer.Question }, cancellationToken);
        answer.Feedback = evaluation.Result;
        _answers.Update(answer);
        await _answers.SaveChangesAsync(cancellationToken);
        return new InterviewAnswerResponse(answer.Id, answer.Question, answer.Answer, answer.Score, answer.Feedback);
    }
    private async Task<InterviewSessionResponse> MapAsync(InterviewSession session, CancellationToken ct)
    { var answers = await _answers.GetAllAsync(a => a.InterviewSessionId == session.Id, ct); return new InterviewSessionResponse(session.Id, session.JobId, session.Title, session.InterviewType, session.StartedAtUtc, answers.Select(a => new InterviewAnswerResponse(a.Id, a.Question, a.Answer, a.Score, a.Feedback)).ToArray()); }
}

public sealed class JobAlertService : IJobAlertService
{
    private readonly IRepository<CandidateProfile> _candidates;
    private readonly IRepository<JobAlert> _alerts;
    public JobAlertService(IRepository<CandidateProfile> candidates, IRepository<JobAlert> alerts) { _candidates = candidates; _alerts = alerts; }
    public async Task<IReadOnlyList<JobAlertDto>> ListAsync(string userId, int candidateId, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        return (await _alerts.GetAllAsync(alert => alert.CandidateProfileId == candidateId, cancellationToken)).OrderByDescending(alert => alert.CreatedAt).Select(Map).ToArray();
    }
    public async Task<JobAlertDto> CreateAsync(string userId, int candidateId, JobAlertUpsertDto request, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var alert = new JobAlert { CandidateProfileId = candidateId, JobTitle = request.JobTitle.Trim(), Location = request.Location.Trim(), MinimumSalary = request.MinimumSalary, MinimumExperience = request.MinimumExperience, RequiredSkills = request.RequiredSkills.Trim() };
        await _alerts.AddAsync(alert, cancellationToken); await _alerts.SaveChangesAsync(cancellationToken); return Map(alert);
    }
    public async Task<bool> DeactivateAsync(string userId, int candidateId, int alertId, CancellationToken cancellationToken = default)
    {
        await WorkspaceGuard.CandidateAsync(_candidates, userId, candidateId, cancellationToken);
        var alert = await _alerts.GetByIdAsync(alertId, cancellationToken);
        if (alert is null || alert.CandidateProfileId != candidateId) return false;
        alert.IsActive = false; _alerts.Update(alert); await _alerts.SaveChangesAsync(cancellationToken); return true;
    }
    private static JobAlertDto Map(JobAlert a) => new(a.Id, a.JobTitle, a.Location, a.MinimumSalary, a.MinimumExperience, a.RequiredSkills, a.IsActive, a.LastCheckedAt);
}
