using FashionCatalog.Application.Abstractions;
using FashionCatalog.Application.Common;
using FashionCatalog.Application.Common.Errors;
using FashionCatalog.Application.Common.Exceptions;
using FashionCatalog.Application.Features.Products;
using FashionCatalog.Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace FashionCatalog.Application.Features.Variants;

public sealed class VariantService(
    IAppDbContext dbContext,
    IStockWriter stockWriter,
    IValidator<CreateVariantRequest> createValidator,
    IValidator<UpdateVariantRequest> updateValidator,
    IValidator<StockAdjustmentRequest> stockValidator,
    HybridCache cache,
    ILogger<VariantService> logger)
{
    public async Task<VariantDto> AddAsync(Guid productId, CreateVariantRequest request, CancellationToken cancellationToken)
    {
        request = request.Normalize();
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var product = await LoadProductWithVariantsAsync(productId, cancellationToken);
        if (product.HasVariantWith(request.Size, request.Color))
        {
            throw DuplicateSizeColor();
        }

        // SKUs of deleted products stay taken (SKUs are never reused). The unique index still backs this up.
        if (await dbContext.ProductVariants.IgnoreQueryFilters().AnyAsync(variant => variant.Sku == request.Sku, cancellationToken))
        {
            throw new ConflictException(ErrorCodes.SkuDuplicate, $"SKU '{request.Sku}' is already in use.")
            {
                Extensions = new Dictionary<string, object?> { ["field"] = "sku" },
            };
        }

        var variant = new ProductVariant
        {
            Sku = request.Sku,
            Size = request.Size,
            Color = request.Color,
            Price = request.Price,
            Stock = request.Stock,
            IsActive = request.IsActive,
        };
        product.Variants.Add(variant);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.InvalidateProductAsync(productId, cancellationToken);

        return variant.ToDto();
    }

    public async Task<VariantDto> UpdateAsync(
        Guid productId, Guid variantId, UpdateVariantRequest request, string? ifMatch, CancellationToken cancellationToken)
    {
        var expectedVersion = ETagHelper.ParseIfMatch(ifMatch, StaleVersion);
        request = request.Normalize();
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var product = await LoadProductWithVariantsAsync(productId, cancellationToken);
        var variant = product.Variants.FirstOrDefault(variant => variant.Id == variantId) ?? throw VariantNotFound(variantId);

        if (product.HasVariantWith(request.Size, request.Color, exceptVariantId: variant.Id))
        {
            throw DuplicateSizeColor();
        }

        variant.Size = request.Size;
        variant.Color = request.Color;
        variant.Price = request.Price;
        variant.IsActive = request.IsActive;

        // Deactivating the last active variant of an Active product would break the product rule.
        if (!product.CanHaveStatus(product.Status))
        {
            throw new BusinessRuleException(ErrorCodes.ProductNoActiveVariant,
                "This is the last active variant of an Active product. Archive or draft the product first.");
        }

        // Same optimistic concurrency as products: UPDATE ... WHERE id = @id AND xmin = @expectedVersion.
        dbContext.Entry(variant).Property(entity => entity.Version).OriginalValue = expectedVersion;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw StaleVersion();
        }

        await cache.InvalidateProductAsync(productId, cancellationToken);
        return variant.ToDto();
    }

    public async Task<StockAdjustmentResponse> AdjustStockAsync(
        Guid variantId, StockAdjustmentRequest request, CancellationToken cancellationToken)
    {
        request = request.Normalize();
        await stockValidator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await stockWriter.TryAdjustAsync(variantId, request.Delta, cancellationToken);
        if (result is null)
        {
            // Nothing was updated: find out why (only now, so the happy path stays one statement).
            var currentStock = await dbContext.ProductVariants
                .Where(variant => variant.Id == variantId) // query filter hides variants of deleted products
                .Select(variant => (int?)variant.Stock)
                .FirstOrDefaultAsync(cancellationToken);

            if (currentStock is null)
            {
                throw VariantNotFound(variantId);
            }

            throw new BusinessRuleException(ErrorCodes.StockInsufficient,
                $"Not enough stock: {currentStock} in stock, cannot apply {request.Delta}.")
            {
                Extensions = new Dictionary<string, object?> { ["currentStock"] = currentStock },
            };
        }

        // The cached product page shows stock, so it must be refreshed too.
        await cache.InvalidateProductAsync(result.ProductId, cancellationToken);

        // No stock ledger in v1: the reason is kept in the structured log.
        logger.LogInformation("Stock of variant {VariantId} adjusted by {Delta} to {Stock}. Reason: {Reason}",
            variantId, request.Delta, result.Stock, request.Reason);

        return new StockAdjustmentResponse(variantId, result.Stock);
    }

    private async Task<Product> LoadProductWithVariantsAsync(Guid productId, CancellationToken cancellationToken) =>
        await dbContext.Products
            .Include(product => product.Variants)
            .FirstOrDefaultAsync(product => product.Id == productId, cancellationToken)
        ?? throw new NotFoundException(ErrorCodes.ProductNotFound, $"Product {productId} was not found.");

    private static ConflictException DuplicateSizeColor() =>
        new(ErrorCodes.VariantDuplicate, "This product already has a variant with this size and colour.")
        {
            Extensions = new Dictionary<string, object?> { ["field"] = "size" },
        };

    private static NotFoundException VariantNotFound(Guid variantId) =>
        new(ErrorCodes.VariantNotFound, $"Variant {variantId} was not found.");

    private static PreconditionFailedException StaleVersion() =>
        new(ErrorCodes.VariantConcurrencyConflict,
            "The variant has changed since you loaded it (If-Match does not match). Reload it and try again.");
}
