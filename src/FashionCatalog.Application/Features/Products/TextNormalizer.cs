namespace FashionCatalog.Application.Features.Products;

internal static class TextNormalizer
{
    /// <summary>"  " or null -> null; "  text " -> "text".</summary>
    public static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
