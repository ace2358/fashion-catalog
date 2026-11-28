using FashionCatalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace FashionCatalog.Application.Abstractions;

/// <summary>
/// What Application services need from the database. Implemented by AppDbContext in Infrastructure,
/// so services never depend on EF configuration or Npgsql directly.
/// </summary>
public interface IAppDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductVariant> ProductVariants { get; }
    DbSet<ProductImage> ProductImages { get; }

    /// <summary>
    /// Products whose name contains <paramref name="text"/>, case-insensitive. Implemented with PostgreSQL
    /// ILIKE (served by the trigram index), which is provider-specific, so it lives in Infrastructure.
    /// </summary>
    IQueryable<Product> ProductsWithNameContaining(string text);

    /// <summary>Used to set the original concurrency token (If-Match version) before saving.</summary>
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
