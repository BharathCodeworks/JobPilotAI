using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.Services;

namespace JobPilotAI.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ICandidateProfileService, CandidateProfileService>();
        services.AddScoped<ISkillService, SkillService>();
        services.AddScoped<IJobService, JobService>();
        services.AddScoped<IResumeService, ResumeService>();
        services.AddScoped<IJobMatchingService, JobMatchingService>();
        services.AddScoped<IApplicationTrackingService, ApplicationTrackingService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IInterviewService, InterviewService>();
        services.AddScoped<IJobAlertService, JobAlertService>();
        return services;
    }
}
