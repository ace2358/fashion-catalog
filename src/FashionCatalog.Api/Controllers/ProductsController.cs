using FashionCatalog.Application.Common;
using FashionCatalog.Application.Features.Products;
using FashionCatalog.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace FashionCatalog.Api.Controllers;

/// <summary>Thin controller: binds the request, calls ProductService, sets HTTP headers.</summary>
[ApiController]
[Route("api/v1/products")]
[Produces("application/json")]
public sealed class ProductsController(ProductService productService) : ControllerBase
{
    private const string ProblemJson = "application/problem+json";

    /// <summary>
    /// Paged product list. Variant filters (price, size, color) must all match the same variant.
    /// Sort: name, -name, price, -price, createdAt, -createdAt (default). pageSize max 100.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<ProductListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<ActionResult<PagedResponse<ProductListItemDto>>> ListAsync(
        [FromQuery] string? q,
        [FromQuery] Guid? categoryId,
        [FromQuery] ProductStatus? status,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? size,
        [FromQuery] string? color,
        [FromQuery] string sort = ProductListQuery.DefaultSort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = ProductListQuery.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        // Separate parameters (not one [FromQuery] object) so OpenAPI lists them with camelCase names.
        var query = new ProductListQuery
        {
            Q = q,
            CategoryId = categoryId,
            Status = status,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Size = size,
            Color = color,
            Sort = sort,
            Page = page,
            PageSize = pageSize,
        };
        return await productService.ListAsync(query, cancellationToken);
    }

    /// <summary>Product with its variants and images. Returns the version as ETag; 304 if If-None-Match matches.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<ActionResult<ProductDto>> GetByIdAsync(
        Guid id,
        [FromHeader(Name = "If-None-Match")] string? ifNoneMatch,
        CancellationToken cancellationToken)
    {
        var product = await productService.GetByIdAsync(id, cancellationToken);
        Response.Headers.ETag = ETagHelper.Format(product.Version);

        // The client already has this version: no body needed.
        if (ETagHelper.Matches(ifNoneMatch, product.Version))
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return product;
    }

    /// <summary>Creates a product with at least one variant, in one transaction.</summary>
    [HttpPost]
    [ProducesResponseType<ProductDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    public async Task<ActionResult<ProductDto>> CreateAsync(
        CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await productService.CreateAsync(request, cancellationToken);
        Response.Headers.ETag = ETagHelper.Format(product.Version);
        return CreatedAtAction(nameof(GetByIdAsync), new { id = product.Id }, product);
    }

    /// <summary>Replaces the product fields (not variants). Requires If-Match with the ETag from GET.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired, ProblemJson)]
    public async Task<ActionResult<ProductDto>> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        var product = await productService.UpdateAsync(id, request, ifMatch, cancellationToken);
        Response.Headers.ETag = ETagHelper.Format(product.Version);
        return product;
    }

    /// <summary>Soft-deletes the product; it then returns 404 everywhere.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await productService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
