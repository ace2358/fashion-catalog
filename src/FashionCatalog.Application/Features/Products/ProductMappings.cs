using System.Linq.Expressions;
using System.Text.Json;
using FashionCatalog.Domain.Entities;

namespace FashionCatalog.Application.Features.Products;

internal static class ProductMappings
{
    /// <summary>
    /// Projection used inside the EF query (Select), so only the needed columns are read and no entity
    /// is tracked. Written by hand, no AutoMapper.
    /// </summary>
    public static readonly Expression<Func<Product, ProductDto>> ToDto = product => new ProductDto(
        product.Id,
        product.Name,
        product.Slug,
        product.Description,
        product.Brand,
        product.CategoryId,
        product.Category.Name,
        product.Status,
        AttributesToDictionary(product.Attributes), // runs in C# after the row is read
        product.CreatedAt,
        product.UpdatedAt,
        product.Version,
        product.Variants
            .OrderBy(variant => variant.Sku)
            .Select(variant => new VariantDto(
                variant.Id, variant.Sku, variant.Size, variant.Color,
                variant.Price, variant.Stock, variant.IsActive, variant.Version))
            .ToList(),
        product.Images
            .OrderBy(image => image.SortOrder)
            .Select(image => new ProductImageDto(image.Id, image.Url, image.SortOrder, image.AltText))
            .ToList());

    /// <summary>List row: the aggregates (MIN/MAX/SUM/COUNT, first image) are computed by PostgreSQL.</summary>
    public static readonly Expression<Func<Product, ProductListItemDto>> ToListItemDto = product => new ProductListItemDto(
        product.Id,
        product.Name,
        product.Slug,
        product.Brand,
        product.CategoryId,
        product.Category.Name,
        product.Status,
        product.Variants.Min(variant => (decimal?)variant.Price),
        product.Variants.Max(variant => (decimal?)variant.Price),
        product.Variants.Sum(variant => variant.Stock),
        product.Variants.Count(),
        product.Images.OrderBy(image => image.SortOrder).Select(image => image.Url).FirstOrDefault(),
        product.CreatedAt,
        product.UpdatedAt);

    public static JsonDocument AttributesToDocument(Dictionary<string, JsonElement>? attributes) =>
        JsonSerializer.SerializeToDocument(attributes ?? []);

    public static Dictionary<string, JsonElement> AttributesToDictionary(JsonDocument attributes) =>
        attributes.Deserialize<Dictionary<string, JsonElement>>() ?? [];
}
