using System.Text.Json;
using FashionCatalog.Domain.Enums;

namespace FashionCatalog.Application.Features.Products;

/// <summary>
/// Body of POST /api/v1/products. Parameters without a default are required: the JSON serializer
/// rejects the request (400) if they are missing or null.
/// </summary>
public sealed record CreateProductRequest(
    string Name,
    Guid CategoryId,
    IReadOnlyList<CreateVariantRequest> Variants,
    string? Description = null,
    string? Brand = null,
    ProductStatus Status = ProductStatus.Draft,
    Dictionary<string, JsonElement>? Attributes = null)
{
    /// <summary>Trims text and normalises SKUs/sizes before validation, so rules see clean values.</summary>
    public CreateProductRequest Normalize() => this with
    {
        Name = Name.Trim(),
        Description = TextNormalizer.TrimToNull(Description),
        Brand = TextNormalizer.TrimToNull(Brand),
        // A JSON array can still contain null items; they stay null and the validator reports them.
        Variants = Variants.Select(variant => variant?.Normalize()!).ToList(),
    };
}

/// <summary>One variant inside <see cref="CreateProductRequest"/>.</summary>
public sealed record CreateVariantRequest(
    string Sku,
    string Size,
    string Color,
    decimal Price,
    int Stock = 0,
    bool IsActive = true)
{
    public CreateVariantRequest Normalize() => this with
    {
        Sku = Sku.Trim().ToUpperInvariant(),
        Size = Size.Trim().ToUpperInvariant(),
        Color = Color.Trim(),
    };
}
