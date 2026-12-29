using JobPilotAI.Application.Interfaces;
using JobPilotAI.Application.Services;

namespace JobPilotAI.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ICandidateProfileService, CandidateProfileService>();
        return services;
    }
}
