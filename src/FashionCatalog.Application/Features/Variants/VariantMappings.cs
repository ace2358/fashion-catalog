using FashionCatalog.Application.Features.Products;
using FashionCatalog.Domain.Entities;

namespace FashionCatalog.Application.Features.Variants;

internal static class VariantMappings
{
    /// <summary>In-memory mapping of a tracked variant after SaveChanges (Version is then the new xmin).</summary>
    public static VariantDto ToDto(this ProductVariant variant) => new(
        variant.Id, variant.Sku, variant.Size, variant.Color,
        variant.Price, variant.Stock, variant.IsActive, variant.Version);
}
