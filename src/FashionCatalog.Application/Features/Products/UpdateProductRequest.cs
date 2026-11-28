using System.Text.Json;
using FashionCatalog.Domain.Enums;

namespace FashionCatalog.Application.Features.Products;

/// <summary>
/// Body of PUT /api/v1/products/{id}. PUT replaces the product fields (not the variants):
/// an omitted optional field is cleared.
/// </summary>
public sealed record UpdateProductRequest(
    string Name,
    Guid CategoryId,
    ProductStatus Status,
    string? Description = null,
    string? Brand = null,
    Dictionary<string, JsonElement>? Attributes = null)
{
    public UpdateProductRequest Normalize() => this with
    {
        Name = Name.Trim(),
        Description = TextNormalizer.TrimToNull(Description),
        Brand = TextNormalizer.TrimToNull(Brand),
    };
}
