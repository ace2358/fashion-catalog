using FashionCatalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FashionCatalog.Infrastructure.Persistence.Configurations;

internal sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("product_images");

        builder.HasKey(image => image.Id);
        builder.Property(image => image.Id).ValueGeneratedNever(); // Guid v7 is set in the domain

        builder.Property(image => image.Url).HasMaxLength(ProductImage.UrlMaxLength).IsRequired();
        builder.Property(image => image.AltText).HasMaxLength(ProductImage.AltTextMaxLength);

        // Images are always loaded per product, in display order.
        builder.HasIndex(image => new { image.ProductId, image.SortOrder });

        // Images of a soft-deleted product are hidden too.
        builder.HasQueryFilter(image => image.Product.DeletedAt == null);
    }
}
