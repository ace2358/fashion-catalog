using System.ComponentModel.DataAnnotations;

namespace FashionCatalog.Api.Options;

/// <summary>Bound from the "Cors" section: which browser origins (the React app) may call the API.</summary>
public sealed class CorsPolicyOptions
{
    public const string SectionName = "Cors";

    [Required, MinLength(1)]
    public string[] AllowedOrigins { get; init; } = [];
}
