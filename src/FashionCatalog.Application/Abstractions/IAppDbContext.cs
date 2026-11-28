using FashionCatalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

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

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
