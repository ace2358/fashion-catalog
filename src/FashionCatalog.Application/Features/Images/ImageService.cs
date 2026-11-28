using FashionCatalog.Application.Abstractions;
using FashionCatalog.Application.Common;
using FashionCatalog.Application.Common.Errors;
using FashionCatalog.Application.Common.Exceptions;
using FashionCatalog.Application.Features.Products;
using FashionCatalog.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace FashionCatalog.Application.Features.Images;

public sealed class ImageService(
    IAppDbContext dbContext,
    IFileStorage fileStorage,
    IValidator<UploadImageRequest> validator,
    HybridCache cache,
    ILogger<ImageService> logger)
{
    public async Task<ProductImageDto> UploadAsync(Guid productId, UploadImageRequest request, CancellationToken cancellationToken)
    {
        request = request.Normalize();
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var product = await dbContext.Products
                          .Include(product => product.Images)
                          .FirstOrDefaultAsync(product => product.Id == productId, cancellationToken)
                      ?? throw new NotFoundException(ErrorCodes.ProductNotFound, $"Product {productId} was not found.");

        if (!product.CanAddImage())
        {
            throw new BusinessRuleException(ErrorCodes.ImageLimitReached,
                $"A product can have at most {Product.MaxImages} images.");
        }

        await using var buffer = new MemoryStream();
        var extension = await ReadImageAsync(request.Content!, buffer, cancellationToken);

        // The file name is generated here: the client's name is never used on disk.
        var url = await fileStorage.SaveAsync($"{productId}/{Guid.CreateVersion7()}{extension}", buffer, cancellationToken);

        var image = new ProductImage { Url = url, AltText = request.AltText, SortOrder = product.NextImageSortOrder() };
        product.Images.Add(image);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // The row was not saved: remove the file again so no orphan is left behind.
            await fileStorage.DeleteAsync(url, CancellationToken.None);
            throw;
        }

        await cache.InvalidateProductAsync(productId, cancellationToken);
        return new ProductImageDto(image.Id, image.Url, image.SortOrder, image.AltText);
    }

    /// <summary>
    /// Copies the upload (max 5 MB, checked by the validator) into <paramref name="buffer"/> and detects its type
    /// from the first bytes, before anything is stored. Leaves the buffer at position 0, ready to save.
    /// </summary>
    private static async Task<string> ReadImageAsync(Stream content, MemoryStream buffer, CancellationToken cancellationToken)
    {
        await content.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        return ImageFileType.DetectExtension(buffer.GetBuffer().AsSpan(0, (int)buffer.Length))
               ?? throw new ValidationException([new ValidationFailure("File", "Only JPEG, PNG and WebP images are allowed.")]);
    }

    public async Task DeleteAsync(Guid productId, Guid imageId, CancellationToken cancellationToken)
    {
        // The query filter hides images of deleted products, so those are 404 too.
        var image = await dbContext.ProductImages
                        .FirstOrDefaultAsync(image => image.Id == imageId && image.ProductId == productId, cancellationToken)
                    ?? throw new NotFoundException(ErrorCodes.ImageNotFound, $"Image {imageId} was not found.");

        dbContext.ProductImages.Remove(image);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.InvalidateProductAsync(productId, cancellationToken);

        // Row first, file second: if deleting the file fails we only leave an unused file,
        // never a product pointing to a missing image.
        try
        {
            await fileStorage.DeleteAsync(image.Url, cancellationToken);
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "Image {ImageId} was deleted but its file could not be removed", imageId);
        }
    }
}
