using FashionCatalog.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FashionCatalog.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Development only (called from Program.cs): applies pending migrations, then seeds demo data
    /// if the database is empty. Production would run migrations as a separate deployment step.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

        await dbContext.Database.MigrateAsync(cancellationToken);
        await DatabaseSeeder.SeedAsync(dbContext, logger, cancellationToken);
    }
}
