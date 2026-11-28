using FashionCatalog.Application.Abstractions;
using FashionCatalog.Application.Common;
using FashionCatalog.Application.Common.Errors;
using FashionCatalog.Application.Common.Exceptions;
using FashionCatalog.Domain.Entities;
using FashionCatalog.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace FashionCatalog.Application.Features.Products;

public sealed class ProductService(
    IAppDbContext dbContext,
    IValidator<CreateProductRequest> createValidator,
    IValidator<UpdateProductRequest> updateValidator,
    IValidator<ProductListQuery> listQueryValidator,
    HybridCache cache,
    TimeProvider timeProvider)
{
    public async Task<PagedResponse<ProductListItemDto>> ListAsync(
        ProductListQuery query, CancellationToken cancellationToken)
    {
        await listQueryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var search = TextNormalizer.TrimToNull(query.Q);
        var products = (search is null ? dbContext.Products : dbContext.ProductsWithNameContaining(search))
            .AsNoTracking()
            .ApplyFilters(query);

        // Two queries: COUNT(*) for the pager, then one page of rows. Offset paging is fine for an
        // admin list capped at 100 rows per page (keyset paging is the documented improvement).
        var totalCount = await products.CountAsync(cancellationToken);
        var offset = (query.Page - 1) * query.PageSize;

        List<ProductListItemDto> items = [];
        if (offset < totalCount) // skip the second query for an empty result or a page past the end
        {
            items = await products
                .ApplySort(query.Sort)
                .Skip(offset)
                .Take(query.PageSize)
                .Select(ProductMappings.ToListItemDto)
                .ToListAsync(cancellationToken);
        }

        return new PagedResponse<ProductListItemDto>(items, query.Page, query.PageSize, totalCount);
    }

    /// <summary>
    /// Cached for 10 minutes under the tag product:{id}; every write to the product removes the tag.
    /// For display only: stock decisions never read this (they use one SQL UPDATE, see StockWriter).
    /// </summary>
    public async Task<ProductDto> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(
            ProductCache.Key(id),
            async token => await LoadProductAsync(id, token),
            tags: [ProductCache.Tag(id)],
            cancellationToken: cancellationToken);

    private async Task<ProductDto> LoadProductAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products
            .AsNoTracking()
            .Where(product => product.Id == id)
            .Select(ProductMappings.ToDto)
            .FirstOrDefaultAsync(cancellationToken);

        // Throwing (instead of returning null) means "not found" is never cached, so requests for random ids
        // cannot fill the cache.
        return product ?? throw ProductNotFound(id);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        request = request.Normalize();
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureSkusAreFreeAsync(request.Variants, cancellationToken);

        var product = new Product
        {
            Name = request.Name,
            Slug = SlugGenerator.Generate(request.Name, Product.SlugMaxLength),
            Description = request.Description,
            Brand = request.Brand,
            CategoryId = request.CategoryId,
            Attributes = ProductMappings.AttributesToDocument(request.Attributes),
        };
        product.Variants.AddRange(request.Variants.Select(variant => new ProductVariant
        {
            Sku = variant.Sku,
            Size = variant.Size,
            Color = variant.Color,
            Price = variant.Price,
            Stock = variant.Stock,
            IsActive = variant.IsActive,
        }));

        EnsureStatusAllowed(product, request.Status);
        product.Status = request.Status;

        // Product and all its variants are inserted by one SaveChanges = one database transaction.
        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDto> UpdateAsync(
        Guid id, UpdateProductRequest request, string? ifMatch, CancellationToken cancellationToken)
    {
        var expectedVersion = ETagHelper.ParseIfMatch(ifMatch, StaleVersion);
        request = request.Normalize();
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var product = await dbContext.Products
                          .Include(product => product.Variants) // needed for the "Active needs an active variant" rule
                          .FirstOrDefaultAsync(product => product.Id == id, cancellationToken)
                      ?? throw ProductNotFound(id);

        if (product.CategoryId != request.CategoryId)
        {
            await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        }

        EnsureStatusAllowed(product, request.Status);
        ApplyChanges(product, request);

        // Optimistic concurrency: make EF compare against the version the CLIENT saw (from If-Match),
        // not the one we just loaded. The UPDATE becomes "... WHERE id = @id AND xmin = @expectedVersion";
        // if someone saved in between, 0 rows change and EF throws DbUpdateConcurrencyException.
        dbContext.Entry(product).Property(product => product.Version).OriginalValue = expectedVersion;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw StaleVersion();
        }

        await cache.InvalidateProductAsync(id, cancellationToken);
        return await GetByIdAsync(id, cancellationToken); // reloads from the database and re-fills the cache
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.FirstOrDefaultAsync(product => product.Id == id, cancellationToken)
                      ?? throw ProductNotFound(id);

        // Soft delete: the global query filter hides the product (and its variants/images) from now on.
        product.DeletedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.InvalidateProductAsync(id, cancellationToken);
    }

    private static void ApplyChanges(Product product, UpdateProductRequest request)
    {
        product.Name = request.Name;
        product.Slug = SlugGenerator.Generate(request.Name, Product.SlugMaxLength);
        product.Description = request.Description;
        product.Brand = request.Brand;
        product.CategoryId = request.CategoryId;
        product.Status = request.Status;
        product.Attributes = ProductMappings.AttributesToDocument(request.Attributes);
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
        {
            // Reported like any other invalid field, so a form can show it next to the category picker.
            throw new ValidationException([new ValidationFailure("CategoryId", "Category does not exist.")]);
        }
    }

    /// <summary>
    /// Friendly 409 that names the exact field (variants[i].sku). The unique index is still the real guarantee:
    /// if two requests race past this check, the database rejects the second one (also mapped to 409).
    /// </summary>
    private async Task EnsureSkusAreFreeAsync(IReadOnlyList<CreateVariantRequest> variants, CancellationToken cancellationToken)
    {
        var skus = variants.Select(variant => variant.Sku).ToList();
        var takenSkus = await dbContext.ProductVariants
            .IgnoreQueryFilters() // SKUs of deleted products stay taken: SKUs are never reused
            .Where(variant => skus.Contains(variant.Sku))
            .Select(variant => variant.Sku)
            .ToListAsync(cancellationToken);

        if (takenSkus.Count == 0)
        {
            return;
        }

        var index = skus.FindIndex(sku => takenSkus.Contains(sku));
        throw new ConflictException(ErrorCodes.SkuDuplicate, $"SKU '{skus[index]}' is already in use.")
        {
            Extensions = new Dictionary<string, object?> { ["field"] = $"variants[{index}].sku" },
        };
    }

    private static void EnsureStatusAllowed(Product product, ProductStatus status)
    {
        if (!product.CanHaveStatus(status))
        {
            throw new BusinessRuleException(ErrorCodes.ProductNoActiveVariant,
                "A product can only be Active if it has at least one active variant.");
        }
    }

    private static NotFoundException ProductNotFound(Guid id) =>
        new(ErrorCodes.ProductNotFound, $"Product {id} was not found.");

    private static PreconditionFailedException StaleVersion() =>
        new(ErrorCodes.ProductConcurrencyConflict,
            "The product has changed since you loaded it (If-Match does not match). Reload it and try again.");
}
