using System.Text.Json;
using FashionCatalog.Domain.Enums;

namespace FashionCatalog.Application.Features.Products;

/// <summary>
/// Full product as returned by GET/POST/PUT. <see cref="Version"/> is the same value as the ETag header.
/// </summary>
public sealed record ProductDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? Brand,
    Guid CategoryId,
    string CategoryName,
    ProductStatus Status,
    Dictionary<string, JsonElement> Attributes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    uint Version,
    IReadOnlyList<VariantDto> Variants,
    IReadOnlyList<ProductImageDto> Images);

/// <summary>A variant. <see cref="Version"/> is what the client sends as If-Match to update this variant.</summary>
public sealed record VariantDto(
    Guid Id,
    string Sku,
    string Size,
    string Color,
    decimal Price,
    int Stock,
    bool IsActive,
    uint Version);

public sealed record ProductImageDto(
    Guid Id,
    string Url,
    int SortOrder,
    string? AltText);
