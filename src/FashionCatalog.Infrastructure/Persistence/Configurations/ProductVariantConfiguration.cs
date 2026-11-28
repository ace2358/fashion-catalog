using FashionCatalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FashionCatalog.Infrastructure.Persistence.Configurations;

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("product_variants", table =>
        {
            // Last line of defence: even a buggy code path cannot store a negative price or stock.
            table.HasCheckConstraint("ck_product_variants_price_non_negative", "price >= 0");
            table.HasCheckConstraint("ck_product_variants_stock_non_negative", "stock >= 0");
        });

        builder.HasKey(variant => variant.Id);
        builder.Property(variant => variant.Id).ValueGeneratedNever(); // Guid v7 is set in the domain

        builder.Property(variant => variant.Sku).HasMaxLength(ProductVariant.SkuMaxLength).IsRequired();
        builder.Property(variant => variant.Size).HasMaxLength(ProductVariant.SizeMaxLength).IsRequired();
        builder.Property(variant => variant.Color).HasMaxLength(ProductVariant.ColorMaxLength).IsRequired();
        builder.Property(variant => variant.Price).HasPrecision(18, 2);
        // No database default for IsActive: with a bool default of true, EF would treat an explicit
        // "false" as "not set" and the database would store true. The domain defaults it instead.

        builder.Property(variant => variant.Version).IsRowVersion(); // xmin, see ProductConfiguration

        // SKUs are never reused, so the unique index covers all rows (including deleted products).
        builder.HasIndex(variant => variant.Sku).IsUnique();

        // One row per size/colour within a product. Also serves "variants of product X" lookups.
        builder.HasIndex(variant => new { variant.ProductId, variant.Size, variant.Color }).IsUnique();

        // Variants of a soft-deleted product are hidden too (same rule as the product filter).
        builder.HasQueryFilter(variant => variant.Product.DeletedAt == null);
    }
}
