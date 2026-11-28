namespace FashionCatalog.Domain.Entities;

public sealed class ProductImage
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    /// <summary>Public URL of the stored file, e.g. /uploads/{productId}/{guid}.webp.</summary>
    public required string Url { get; set; }
    public int SortOrder { get; set; }
    public string? AltText { get; set; }
}
