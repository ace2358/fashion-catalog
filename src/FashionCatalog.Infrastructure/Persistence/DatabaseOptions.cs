using System.ComponentModel.DataAnnotations;

namespace FashionCatalog.Infrastructure.Persistence;

/// <summary>
/// Bound from the "Database" section. The connection string holds a password, so it comes from
/// user-secrets or the Database__ConnectionString environment variable, never appsettings.json.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;
}
