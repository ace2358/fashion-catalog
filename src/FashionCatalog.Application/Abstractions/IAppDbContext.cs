namespace FashionCatalog.Application.Abstractions;

/// <summary>
/// What Application services need from the database. Implemented by AppDbContext in Infrastructure,
/// so services never depend on EF configuration or Npgsql directly. DbSets are added in slice B1.
/// </summary>
public interface IAppDbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
