using Microsoft.Extensions.Caching.Hybrid;

namespace FashionCatalog.Application.Common;

/// <summary>
/// Cache naming for GET /products/{id}. Entries are tagged per product, so any write to the product,
/// its variants, stock or images removes everything cached for it with one call (duration: 10 min,
/// set in AddApplication).
/// </summary>
public static class ProductCache
{
    public static string Key(Guid productId) => $"product:{productId}";

    public static string Tag(Guid productId) => $"product:{productId}";

    /// <summary>Call only AFTER SaveChanges succeeded, so a failed write never empties the cache for nothing.</summary>
    public static ValueTask InvalidateProductAsync(this HybridCache cache, Guid productId, CancellationToken cancellationToken) =>
        cache.RemoveByTagAsync(Tag(productId), cancellationToken);
}
