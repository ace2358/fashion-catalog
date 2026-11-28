using FashionCatalog.Application.Features.Categories;
using Microsoft.AspNetCore.Mvc;

namespace FashionCatalog.Api.Controllers;

/// <summary>Read-only categories (used by the product form and the list filter).</summary>
[ApiController]
[Route("api/v1/categories")]
[Produces("application/json")]
public sealed class CategoriesController(CategoryService categoryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> ListAsync(CancellationToken cancellationToken)
    {
        var categories = await categoryService.ListAsync(cancellationToken);
        return Ok(categories);
    }
}
