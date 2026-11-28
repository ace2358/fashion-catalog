using FashionCatalog.Application.Features.Products;
using FashionCatalog.Domain.Enums;

namespace FashionCatalog.Api.Tests.Infrastructure;

/// <summary>Request builders with sensible defaults. Every call uses a unique suffix, so tests never clash.</summary>
public static class TestData
{
    public static string Unique() => Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    public static CreateVariantRequest Variant(
        string? sku = null, string size = "M", string color = "Red", decimal price = 199_000m, int stock = 10) =>
        new(sku ?? $"TEST-{Unique()}", size, color, price, stock);

    public static CreateProductRequest Product(
        Guid categoryId, ProductStatus status = ProductStatus.Active, params CreateVariantRequest[] variants) =>
        new(
            Name: $"Test product {Unique()}",
            CategoryId: categoryId,
            Variants: variants.Length > 0 ? variants : [Variant()],
            Brand: "Test brand",
            Status: status);
}
