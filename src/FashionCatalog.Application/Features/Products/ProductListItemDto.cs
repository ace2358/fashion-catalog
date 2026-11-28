using FashionCatalog.Domain.Enums;

namespace FashionCatalog.Application.Features.Products;

/// <summary>
/// One row of the product table: product fields plus aggregates over its variants, computed in SQL.
/// Prices are null only if a product has no variants (cannot happen through the API).
/// </summary>
public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string? Brand,
    Guid CategoryId,
    string CategoryName,
    ProductStatus Status,
    decimal? MinPrice,
    decimal? MaxPrice,
    int TotalStock,
    int VariantCount,
    string? ThumbnailUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
