using FashionCatalog.Application.Common;
using FashionCatalog.Application.Features.Products;
using FashionCatalog.Application.Features.Variants;
using Microsoft.AspNetCore.Mvc;

namespace FashionCatalog.Api.Controllers;

/// <summary>Variants of a product, and the atomic stock-adjustment endpoint.</summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public sealed class VariantsController(VariantService variantService) : ControllerBase
{
    private const string ProblemJson = "application/problem+json";

    /// <summary>Adds a variant to a product. Location points to the product, which lists its variants.</summary>
    [HttpPost("products/{productId:guid}/variants")]
    [ProducesResponseType<VariantDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<ActionResult<VariantDto>> AddAsync(
        Guid productId, CreateVariantRequest request, CancellationToken cancellationToken)
    {
        var variant = await variantService.AddAsync(productId, request, cancellationToken);
        Response.Headers.ETag = ETagHelper.Format(variant.Version);
        return CreatedAtAction(nameof(ProductsController.GetByIdAsync), "Products", new { id = productId }, variant);
    }

    /// <summary>Updates size, colour, price and active flag. Requires If-Match with the variant's version.</summary>
    [HttpPut("products/{productId:guid}/variants/{variantId:guid}")]
    [ProducesResponseType<VariantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired, ProblemJson)]
    public async Task<ActionResult<VariantDto>> UpdateAsync(
        Guid productId,
        Guid variantId,
        UpdateVariantRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        var variant = await variantService.UpdateAsync(productId, variantId, request, ifMatch, cancellationToken);
        Response.Headers.ETag = ETagHelper.Format(variant.Version);
        return variant;
    }

    /// <summary>
    /// Adds or removes stock atomically ({ delta, reason }). 422 "stock.insufficient" (with currentStock)
    /// if the stock would go below zero.
    /// </summary>
    [HttpPost("variants/{variantId:guid}/stock-adjustments")]
    [ProducesResponseType<StockAdjustmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<ActionResult<StockAdjustmentResponse>> AdjustStockAsync(
        Guid variantId, StockAdjustmentRequest request, CancellationToken cancellationToken)
    {
        return await variantService.AdjustStockAsync(variantId, request, cancellationToken);
    }
}
