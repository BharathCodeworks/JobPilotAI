using JobPilotAI.Application.DTOs.Jobs;
using JobPilotAI.Application.DTOs.Workspace;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Application.Interfaces;

public interface IApplicationTrackingService
{
    Task<ApplicationResponse> CreateAsync(string userId, int candidateId, ApplicationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApplicationResponse>> ListAsync(string userId, int candidateId, ApplicationStatus? status, CancellationToken cancellationToken = default);
    Task<ApplicationResponse> UpdateStatusAsync(string userId, int candidateId, int applicationId, ApplicationStatusRequest request, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<IReadOnlyList<NotificationResponse>> ListAsync(string userId, int candidateId, bool unreadOnly, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(string userId, int candidateId, CancellationToken cancellationToken = default);
    Task<bool> MarkReadAsync(string userId, int candidateId, int notificationId, CancellationToken cancellationToken = default);
    Task<int> MarkAllReadAsync(string userId, int candidateId, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardResponse> GetAsync(string userId, int candidateId, CancellationToken cancellationToken = default);
}

public interface IInterviewService
{
    Task<InterviewSessionResponse> CreateAsync(string userId, int candidateId, InterviewSessionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InterviewSessionResponse>> ListAsync(string userId, int candidateId, CancellationToken cancellationToken = default);
    Task<InterviewSessionResponse> AddAnswerAsync(string userId, int candidateId, int sessionId, InterviewAnswerRequest request, CancellationToken cancellationToken = default);
    Task<InterviewAnswerResponse> EvaluateAnswerAsync(string userId, int candidateId, int sessionId, int answerId, CancellationToken cancellationToken = default);
}

public interface IJobAlertService
{
    Task<IReadOnlyList<JobAlertDto>> ListAsync(string userId, int candidateId, CancellationToken cancellationToken = default);
    Task<JobAlertDto> CreateAsync(string userId, int candidateId, JobAlertUpsertDto request, CancellationToken cancellationToken = default);
    Task<bool> DeactivateAsync(string userId, int candidateId, int alertId, CancellationToken cancellationToken = default);
}
