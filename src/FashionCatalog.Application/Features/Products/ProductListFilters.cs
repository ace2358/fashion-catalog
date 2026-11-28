using FashionCatalog.Domain.Entities;

namespace FashionCatalog.Application.Features.Products;

/// <summary>Turns a validated <see cref="ProductListQuery"/> into LINQ that EF translates to one SQL query.</summary>
internal static class ProductListFilters
{
    public static IQueryable<Product> ApplyFilters(this IQueryable<Product> products, ProductListQuery query)
    {
        if (query.CategoryId is { } categoryId)
        {
            // Two-level tree (e.g. Men > Shirts): match the category itself or its children.
            products = products.Where(product => product.CategoryId == categoryId
                                                 || product.Category.ParentId == categoryId);
        }

        if (query.Status is { } status)
        {
            products = products.Where(product => product.Status == status);
        }

        var minPrice = query.MinPrice;
        var maxPrice = query.MaxPrice;
        var size = TextNormalizer.TrimToNull(query.Size)?.ToUpperInvariant(); // sizes are stored upper-case
        var color = TextNormalizer.TrimToNull(query.Color)?.ToLowerInvariant();

        if (minPrice is not null || maxPrice is not null || size is not null || color is not null)
        {
            // One EXISTS subquery: the SAME variant must satisfy every variant filter.
            products = products.Where(product => product.Variants.Any(variant =>
                (minPrice == null || variant.Price >= minPrice)
                && (maxPrice == null || variant.Price <= maxPrice)
                && (size == null || variant.Size == size)
                && (color == null || variant.Color.ToLower() == color)));
        }

        return products;
    }

    /// <summary>
    /// Every sort ends with Id as a tie-breaker, so paging is stable when values are equal
    /// (Guid v7 ids are time-ordered, so this also keeps creation order).
    /// </summary>
    public static IQueryable<Product> ApplySort(this IQueryable<Product> products, string sort) => sort switch
    {
        "name" => products.OrderBy(product => product.Name).ThenBy(product => product.Id),
        "-name" => products.OrderByDescending(product => product.Name).ThenBy(product => product.Id),
        "price" => products.OrderBy(product => product.Variants.Min(variant => (decimal?)variant.Price))
            .ThenBy(product => product.Id),
        "-price" => products.OrderByDescending(product => product.Variants.Min(variant => (decimal?)variant.Price))
            .ThenBy(product => product.Id),
        "createdAt" => products.OrderBy(product => product.CreatedAt).ThenBy(product => product.Id),
        _ => products.OrderByDescending(product => product.CreatedAt).ThenByDescending(product => product.Id), // "-createdAt"
    };
}
