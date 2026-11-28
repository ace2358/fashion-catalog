using FashionCatalog.Domain.Entities;
using FashionCatalog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace FashionCatalog.Api.Tests.Infrastructure;

/// <summary>
/// Runs the real API in memory against a real PostgreSQL 17 in Docker (Testcontainers), so tests exercise
/// the same SQL, constraints and xmin concurrency as production. One instance (one container) is shared by
/// every test in the "Api" collection; tests create their own data with unique SKUs/names.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    /// <summary>A leaf category created once for all tests (the Development seed does not run in tests).</summary>
    public Guid CategoryId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" instead of "Development": no automatic migrate/seed, no user-secrets, no Swagger.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:ConnectionString", _postgres.GetConnectionString());
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Accessing Services starts the API; then create the schema and the one category tests need.
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();

        var category = new Category { Name = "Test category", Slug = "test-category" };
        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync();
        CategoryId = category.Id;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

/// <summary>All integration tests share one <see cref="ApiFactory"/> (and so one database container).</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
