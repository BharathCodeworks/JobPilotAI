using System.ComponentModel.DataAnnotations;
using JobPilotAI.Application.DTOs.Matches;
using JobPilotAI.Domain.Enums;

namespace JobPilotAI.Application.DTOs.Workspace;

public sealed record ApplicationRequest([property: Range(1, int.MaxValue)] int JobId,
    [property: EnumDataType(typeof(ApplicationStatus))] ApplicationStatus Status,
    [property: StringLength(100)] string? Source,
    [property: Range(1, int.MaxValue)] int? ResumeId,
    [property: StringLength(2000)] string? Notes);

public sealed record ApplicationStatusRequest([property: EnumDataType(typeof(ApplicationStatus))] ApplicationStatus Status,
    [property: StringLength(2000)] string? Note,
    [property: StringLength(2000)] string? Notes);

public sealed record ApplicationResponse(int Id, int JobId, string JobTitle, ApplicationStatus Status,
    DateTime? AppliedAtUtc, string Source, int? ResumeId, string? Notes,
    IReadOnlyList<ApplicationHistoryResponse> History);
public sealed record ApplicationHistoryResponse(ApplicationStatus Status, string? Note, DateTime ChangedAtUtc);
public sealed record NotificationResponse(int Id, string Title, string Message, string Type, bool IsRead, DateTime CreatedAtUtc);
public sealed record DashboardResponse(int SavedJobs, int Applications, IReadOnlyDictionary<string, int> ApplicationsByStatus,
    int Interviews, int Offers, int ProfileCompletionPercent, IReadOnlyList<ApplicationResponse> RecentApplications,
    IReadOnlyList<JobMatchDto> RecommendedJobs, IReadOnlyList<string> SkillGapSummary, int UnreadNotifications);
public sealed record InterviewSessionRequest([property: Range(1, int.MaxValue)] int? JobId,
    [property: Required, StringLength(200)] string Title,
    [property: Required, StringLength(100)] string InterviewType);
public sealed record InterviewAnswerRequest([property: Required, StringLength(10000)] string Question,
    [property: Required, StringLength(30000)] string Answer);
public sealed record InterviewAnswerResponse(int Id, string Question, string Answer, decimal? Score, string Feedback);
public sealed record InterviewSessionResponse(int Id, int? JobId, string Title, string InterviewType,
    DateTime StartedAtUtc, IReadOnlyList<InterviewAnswerResponse> Answers);
