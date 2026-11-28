using System.Text.Json;
using FashionCatalog.Domain.Common;
using FashionCatalog.Domain.Enums;

namespace FashionCatalog.Domain.Entities;

public sealed class Product : IAuditableEntity
{
    // Shared by the EF configuration and the request validators, so the limits cannot drift apart.
    public const int NameMinLength = 2;
    public const int NameMaxLength = 200;
    public const int SlugMaxLength = 220;
    public const int DescriptionMaxLength = 4000;
    public const int BrandMaxLength = 100;
    public const int MaxImages = 10;

    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public string? Description { get; set; }
    public string? Brand { get; set; }

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public ProductStatus Status { get; set; } = ProductStatus.Draft;

    /// <summary>
    /// Free-form attributes (material, fit, season ...) stored as jsonb, so new product features
    /// need no schema change.
    /// </summary>
    public JsonDocument Attributes { get; set; } = JsonDocument.Parse("{}");

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Soft delete: set instead of deleting the row; a global query filter hides it.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>Concurrency token, mapped to PostgreSQL's xmin system column. Sent to clients as the ETag.</summary>
    public uint Version { get; set; }

    public List<ProductVariant> Variants { get; } = [];
    public List<ProductImage> Images { get; } = [];

    /// <summary>Business rule: at most <see cref="MaxImages"/> images per product.</summary>
    public bool CanAddImage() => Images.Count < MaxImages;

    /// <summary>Next position at the end of the gallery.</summary>
    public int NextImageSortOrder() => Images.Count == 0 ? 0 : Images.Max(image => image.SortOrder) + 1;

    public bool HasActiveVariant() => Variants.Any(variant => variant.IsActive);

    /// <summary>
    /// Business rule: one variant per size/colour. Colour is compared case-insensitively ("Red" = "red");
    /// sizes are stored upper-case. <paramref name="exceptVariantId"/> skips the variant being edited.
    /// </summary>
    public bool HasVariantWith(string size, string color, Guid? exceptVariantId = null) =>
        Variants.Any(variant => variant.Id != exceptVariantId
                                && string.Equals(variant.Size, size, StringComparison.OrdinalIgnoreCase)
                                && string.Equals(variant.Color, color, StringComparison.OrdinalIgnoreCase));

    /// <summary>Business rule: a product can only be Active if at least one of its variants is active.</summary>
    public bool CanHaveStatus(ProductStatus status) => status != ProductStatus.Active || HasActiveVariant();
}
