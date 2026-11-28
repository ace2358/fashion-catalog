using FashionCatalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FashionCatalog.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", table =>
        {
            table.HasCheckConstraint("ck_products_status", "status IN ('Draft', 'Active', 'Archived')");
        });

        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever(); // Guid v7 is set in the domain

        builder.Property(product => product.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(product => product.Slug).HasMaxLength(Product.SlugMaxLength).IsRequired();
        builder.Property(product => product.Description).HasMaxLength(Product.DescriptionMaxLength);
        builder.Property(product => product.Brand).HasMaxLength(Product.BrandMaxLength);

        builder.Property(product => product.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(product => product.Attributes)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'{}'::jsonb");

        // uint + IsRowVersion: Npgsql maps this to the xmin system column. PostgreSQL changes xmin on
        // every UPDATE, so EF adds "WHERE xmin = @original" and detects lost updates (optimistic concurrency).
        builder.Property(product => product.Version).IsRowVersion();

        builder.HasOne(product => product.Category)
            .WithMany()
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(product => product.Variants)
            .WithOne(variant => variant.Product)
            .HasForeignKey(variant => variant.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(product => product.Images)
            .WithOne(image => image.Product)
            .HasForeignKey(image => image.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Soft delete: every query on products automatically adds "deleted_at IS NULL".
        builder.HasQueryFilter(product => product.DeletedAt == null);

        // Slug is unique among live products only, so a deleted product's slug can be reused.
        builder.HasIndex(product => product.Slug)
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        // Main list query: filter by category + status, newest first.
        builder.HasIndex(product => new { product.CategoryId, product.Status, product.CreatedAt })
            .IsDescending(false, false, true);

        // Lets queries like attributes @> '{"material":"linen"}' use an index.
        builder.HasIndex(product => product.Attributes).HasMethod("gin");

        // Trigram index: makes name ILIKE '%term%' fast (a normal b-tree cannot help a leading %).
        builder.HasIndex(product => product.Name)
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops")
            .HasDatabaseName("ix_products_name_trgm");
    }
}
