namespace FashionCatalog.Domain.Entities;

/// <summary>A product category. ParentId builds a simple tree, e.g. Men > Shirts.</summary>
public sealed class Category
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public required string Slug { get; set; }

    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }
    public List<Category> Children { get; } = [];
}
