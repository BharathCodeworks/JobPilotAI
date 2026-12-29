using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JobPilotAI.Infrastructure.Persistence;

public sealed class JobPilotDbContextFactory : IDesignTimeDbContextFactory<JobPilotDbContext>
{
    public JobPilotDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection is required for EF design-time operations.");
        var options = new DbContextOptionsBuilder<JobPilotDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new JobPilotDbContext(options);
    }
}
