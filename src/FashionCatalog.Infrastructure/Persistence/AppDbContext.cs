using FashionCatalog.Application.Abstractions;
using FashionCatalog.Application.Common.Errors;
using FashionCatalog.Application.Common.Exceptions;
using FashionCatalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FashionCatalog.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    /// <summary>
    /// Unique indexes whose violation (Postgres error 23505) is a normal user error: they become a 409
    /// with a stable code and the field to highlight. Keeps Npgsql knowledge inside Infrastructure.
    /// </summary>
    private static readonly Dictionary<string, (string Code, string Field, string Message)> UniqueIndexErrors = new()
    {
        ["ix_products_slug"] = (ErrorCodes.ProductNameDuplicate, "name", "A product with this name already exists."),
        ["ix_product_variants_sku"] = (ErrorCodes.SkuDuplicate, "sku", "This SKU is already in use."),
        ["ix_product_variants_product_id_size_color"] =
            (ErrorCodes.VariantDuplicate, "size", "This product already has a variant with this size and colour."),
    };

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    public IQueryable<Product> ProductsWithNameContaining(string text)
    {
        // Escape LIKE wildcards so "50%" or "a_b" are searched literally. The escape character must be
        // passed explicitly: the two-argument ILike() generates ESCAPE '', which turns escaping off.
        const string escapeCharacter = @"\";
        var escaped = text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
        var pattern = $"%{escaped}%";
        return Products.Where(product => EF.Functions.ILike(product.Name, pattern, escapeCharacter));
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
            && postgres.ConstraintName is not null
            && UniqueIndexErrors.TryGetValue(postgres.ConstraintName, out var error))
        {
            throw new ConflictException(error.Code, error.Message)
            {
                Extensions = new Dictionary<string, object?> { ["field"] = error.Field },
            };
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Needed for the trigram index on products.name (fast ILIKE '%term%' search).
        modelBuilder.HasPostgresExtension("pg_trgm");

        // Picks up every IEntityTypeConfiguration<T> in Persistence/Configurations.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
