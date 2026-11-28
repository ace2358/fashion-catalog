using FashionCatalog.Api.Middleware;
using FashionCatalog.Application.Features.Images;
using FashionCatalog.Application.Features.Products;
using Microsoft.AspNetCore.Mvc;

namespace FashionCatalog.Api.Controllers;

/// <summary>Product images: multipart upload (JPEG/PNG/WebP, max 5 MB) and delete.</summary>
[ApiController]
[Route("api/v1/products/{productId:guid}/images")]
[Produces("application/json")]
public sealed class ProductImagesController(ImageService imageService) : ControllerBase
{
    private const string ProblemJson = "application/problem+json";

    // 5 MB file + room for the multipart headers and the altText field. The service enforces the exact 5 MB;
    // this limit makes the server stop reading a much bigger body early (413).
    private const long UploadRequestLimit = UploadImageRequest.MaxBytes + 64 * 1024;

    /// <summary>Uploads an image (form fields: file, altText). Location points to the product.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UploadRequestLimit)]
    [ReadFormBeforeBinding]
    [ProducesResponseType<ProductImageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<ActionResult<ProductImageDto>> UploadAsync(
        Guid productId, IFormFile? file, [FromForm] string? altText, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream();
        var request = new UploadImageRequest(content, file?.Length ?? 0, altText);
        var image = await imageService.UploadAsync(productId, request, cancellationToken);
        return CreatedAtAction(nameof(ProductsController.GetByIdAsync), "Products", new { id = productId }, image);
    }

    [HttpDelete("{imageId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> DeleteAsync(Guid productId, Guid imageId, CancellationToken cancellationToken)
    {
        await imageService.DeleteAsync(productId, imageId, cancellationToken);
        return NoContent();
    }
}
