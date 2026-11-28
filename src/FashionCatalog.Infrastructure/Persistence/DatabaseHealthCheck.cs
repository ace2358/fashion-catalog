using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FashionCatalog.Infrastructure.Persistence;

/// <summary>Reports Unhealthy on /health when PostgreSQL cannot be reached.</summary>
internal sealed class DatabaseHealthCheck(AppDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await dbContext.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Cannot connect to the database.");
    }
}
