using JobPilotAI.Application.Interfaces;
using JobPilotAI.Infrastructure.Persistence;
using JobPilotAI.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JobPilotAI.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");

        services.AddDbContext<JobPilotDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        return services;
    }
}
