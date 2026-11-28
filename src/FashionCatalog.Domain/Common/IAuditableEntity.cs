namespace FashionCatalog.Domain.Common;

/// <summary>
/// Entities with created/updated timestamps. The values are set by a SaveChanges interceptor
/// in Infrastructure, never by hand.
/// </summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAt { get; set; }
    DateTimeOffset UpdatedAt { get; set; }
}
