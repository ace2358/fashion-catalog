namespace FashionCatalog.Domain.Entities;

/// <summary>A sellable size/colour combination of a product. Stock lives here in v1.</summary>
public sealed class ProductVariant
{
    // Shared by the EF configuration and the request validators.
    public const int SkuMinLength = 3;
    public const int SkuMaxLength = 64;
    public const int SizeMaxLength = 20;
    public const int ColorMaxLength = 50;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    /// <summary>Upper-case, unique across all variants, never reused.</summary>
    public required string Sku { get; set; }
    public required string Size { get; set; }
    public required string Color { get; set; }

    public decimal Price { get; set; }

    /// <summary>Changed only through the atomic stock-adjustment SQL, never read-modify-write.</summary>
    public int Stock { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Concurrency token (xmin), sent to clients as the variant's ETag.</summary>
    public uint Version { get; set; }
}
