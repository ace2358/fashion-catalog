using FashionCatalog.Domain.Enums;

namespace FashionCatalog.Application.Features.Products;

/// <summary>Filters, sort and paging for GET /api/v1/products (all optional).</summary>
public sealed record ProductListQuery
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const string DefaultSort = "-createdAt";

    /// <summary>Allowed sort values; "-" means descending. "price" sorts by the cheapest variant.</summary>
    public static readonly IReadOnlyList<string> SortOptions = ["name", "-name", "price", "-price", "createdAt", "-createdAt"];

    /// <summary>Text search in the product name (case-insensitive, matches anywhere).</summary>
    public string? Q { get; init; }

    /// <summary>A category or its parent: filtering by "Men" also returns "Men > Shirts".</summary>
    public Guid? CategoryId { get; init; }

    public ProductStatus? Status { get; init; }

    // Variant filters: a product matches if ONE variant meets all of them together
    // (e.g. size M in Red within the price range), not one variant per condition.
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public string? Size { get; init; }
    public string? Color { get; init; }

    public string Sort { get; init; } = DefaultSort;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
}
