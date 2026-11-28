using System.Globalization;

namespace FashionCatalog.Application.Common;

/// <summary>
/// ETags are the row's xmin version in quotes, e.g. "1234". Plain string handling, no HTTP types,
/// so services can use it too.
/// </summary>
public static class ETagHelper
{
    public static string Format(uint version) => $"\"{version.ToString(CultureInfo.InvariantCulture)}\"";

    /// <summary>
    /// Parses an If-Match value. Only a single strong ETag ("1234") is accepted; anything else
    /// (a list, "*", a weak W/"1234") returns false and the caller answers 412.
    /// </summary>
    public static bool TryParse(string? value, out uint version)
    {
        version = 0;
        var trimmed = value?.Trim();
        return trimmed is { Length: > 2 }
               && trimmed[0] == '"'
               && trimmed[^1] == '"'
               && uint.TryParse(trimmed.AsSpan(1, trimmed.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out version);
    }

    /// <summary>
    /// If-None-Match check for GET: true if the header lists this version (or "*"). Uses weak comparison,
    /// as RFC 9110 requires for If-None-Match, so W/"1234" also matches.
    /// </summary>
    public static bool Matches(string? ifNoneMatch, uint version)
    {
        if (string.IsNullOrWhiteSpace(ifNoneMatch))
        {
            return false;
        }

        var current = Format(version);
        return ifNoneMatch.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Any(tag => tag == "*" || tag == current || tag == "W/" + current);
    }
}
