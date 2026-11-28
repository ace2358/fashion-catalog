using FashionCatalog.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace FashionCatalog.Application.Features.Categories;

/// <summary>A category; <see cref="ParentId"/> is null for top-level ones (Men, Women).</summary>
public sealed record CategoryDto(Guid Id, string Name, string Slug, Guid? ParentId);

public sealed class CategoryService(IAppDbContext dbContext)
{
    /// <summary>
    /// Flat list (the client builds the tree from ParentId): top-level categories first, then by name.
    /// Small reference data, so no paging.
    /// </summary>
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.ParentId == null ? 0 : 1)
            .ThenBy(category => category.Name)
            .Select(category => new CategoryDto(category.Id, category.Name, category.Slug, category.ParentId))
            .ToListAsync(cancellationToken);
}
