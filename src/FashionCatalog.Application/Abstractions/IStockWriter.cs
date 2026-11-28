namespace FashionCatalog.Application.Abstractions;

/// <summary>
/// Atomic stock change, implemented with one SQL statement in Infrastructure (StockWriter).
/// Never read stock, change it in C#, and save it back: two requests would overwrite each other.
/// </summary>
public interface IStockWriter
{
    /// <summary>
    /// Adds <paramref name="delta"/> (negative to remove) to the variant's stock if the result stays >= 0.
    /// Returns the new stock, or null if no row was changed (variant missing/deleted, or not enough stock).
    /// </summary>
    Task<int?> TryAdjustAsync(Guid variantId, int delta, CancellationToken cancellationToken);
}
