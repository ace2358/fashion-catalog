namespace FashionCatalog.Domain.Enums;

/// <summary>Stored as text ("Draft", "Active", "Archived") so the database stays readable.</summary>
public enum ProductStatus
{
    Draft,
    Active,
    Archived,
}
