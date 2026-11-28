using FashionCatalog.Application.Abstractions;
using FashionCatalog.Infrastructure.Persistence;
using FashionCatalog.Infrastructure.Persistence.Interceptors;
using FashionCatalog.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace FashionCatalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Fails at startup (not on the first request) if the connection string is missing.
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System); // tests can replace it with a fake clock
        services.AddSingleton<AuditableEntityInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var database = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            options.UseNpgsql(database.ConnectionString, npgsql =>
                    // One product + its variants + images: one SQL query is cheaper than three
                    // (the row multiplication is tiny). Explicit, so EF does not warn about it.
                    npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(serviceProvider.GetRequiredService<AuditableEntityInterceptor>())
                // A unique-index violation is an expected 409 (see AppDbContext), not a server error.
                // Real database failures still reach GlobalExceptionHandler, which logs them at Error.
                .ConfigureWarnings(warnings => warnings.Log(
                    (RelationalEventId.CommandError, LogLevel.Information),
                    (CoreEventId.SaveChangesFailed, LogLevel.Information)));
        });

        // Services ask for IAppDbContext; it is the same scoped AppDbContext instance.
        services.AddScoped<IAppDbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
        services.AddScoped<IStockWriter, StockWriter>();
        services.AddSingleton<IFileStorage, LocalFileStorage>(); // swap for a blob-storage implementation later

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database");

        return services;
    }
}
