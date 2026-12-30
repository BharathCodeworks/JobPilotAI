using JobPilotAI.Application.Interfaces;
using JobPilotAI.Infrastructure.Persistence;
using JobPilotAI.Infrastructure.Repositories;
using JobPilotAI.Infrastructure.Identity;
using JobPilotAI.Infrastructure.Jobs;
using JobPilotAI.Infrastructure.Resumes;
using JobPilotAI.Infrastructure.Ai;
using JobPilotAI.Infrastructure.Inbox;
using JobPilotAI.Application.Configuration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobPilotAI.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");

        services.AddDbContext<JobPilotDbContext>(options => options.UseSqlServer(connectionString));
        services.Configure<InboxSettings>(configuration.GetSection(InboxSettings.SectionName));
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<JobPilotDbContext>().AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(30));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<IEmailSender, ConfiguredEmailSender>();
        services.AddScoped<IJobIngestionService, JobIngestionService>();
        services.AddScoped<JobAlertNotificationDispatcher>();
        services.AddSingleton<IResumeStorage, FileSystemResumeStorage>();
        services.AddSingleton<IResumeTextExtractor, ResumeTextExtractor>();
        services.AddSingleton<IInboxTokenProtector, InboxTokenProtector>();
        services.AddHttpClient<GmailApiClient>();
        services.AddHttpClient<WhatsAppCloudApi>();
        services.AddScoped<IUnifiedInboxService, UnifiedInboxService>();
        services.AddScoped<CompanyResolverService>();
        services.AddScoped<MessageApplicationMatcherService>();
        services.AddSingleton<LinkedInProviderAdapter>();
        services.AddScoped<IMessageFollowUpService, MessageFollowUpService>();
        services.AddScoped<IWhatsAppWebhookProcessor, WhatsAppWebhookProcessor>();
        services.AddScoped<IMessageSyncWorkerService>(sp => (IMessageSyncWorkerService)sp.GetRequiredService<IUnifiedInboxService>());
        services.AddSingleton<IInboxSyncQueue, InboxSyncQueue>();
        services.AddSingleton<IJobSourceProvider>(new UnavailableJobSourceProvider("Naukri"));
        services.AddSingleton<IJobSourceProvider>(new UnavailableJobSourceProvider("LinkedIn"));
        services.AddSingleton<IJobSourceProvider>(new UnavailableJobSourceProvider("Indeed"));
        services.AddSingleton<IJobSourceProvider>(new UnavailableJobSourceProvider("Foundit"));
        services.AddSingleton<IJobSourceProvider>(new UnavailableJobSourceProvider("CompanyCareerSites"));
        if (configuration.GetValue<bool>("JobSources:UseDevelopmentMock"))
            services.AddSingleton<IJobSourceProvider, MockJobSourceProvider>();
        if (configuration.GetValue<bool>("BackgroundJobs:Enabled"))
            services.AddHostedService<JobDiscoveryWorker>();
        services.AddHostedService<InboxSyncWorker>();
        if (configuration.GetValue<bool>("Ai:UseMock"))
            services.AddSingleton<IAiService, MockAiService>();
        else
            services.AddHttpClient<IAiService, OpenAiResponsesService>();
        return services;
    }
}
