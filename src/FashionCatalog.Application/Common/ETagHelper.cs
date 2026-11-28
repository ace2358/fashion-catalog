using System.Globalization;
using FashionCatalog.Application.Common.Errors;
using FashionCatalog.Application.Common.Exceptions;

namespace FashionCatalog.Application.Common;

/// <summary>
/// ETags are a row's xmin version in quotes, e.g. "1234". Plain string handling, no HTTP types,
/// so services can use it too.
/// </summary>
public static class ETagHelper
{
    public static string Format(uint version) => $"\"{version.ToString(CultureInfo.InvariantCulture)}\"";

    /// <summary>
    /// Reads the If-Match header of an update. Missing → 428. Anything that is not a single strong ETag
    /// ("1234") — a list, "*", a weak W/"1234" — cannot match a version, so it is treated as stale (412).
    /// </summary>
    public static uint ParseIfMatch(string? ifMatch, Func<PreconditionFailedException> staleVersion)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            throw new PreconditionRequiredException(ErrorCodes.IfMatchRequired,
                "Send the If-Match header with the ETag/version you loaded.");
        }

        return TryParse(ifMatch, out var version) ? version : throw staleVersion();
    }

    public static bool TryParse(string? value, out uint version)
    {
        version = 0;
        var trimmed = value?.Trim();
        return trimmed is { Length: > 2 }
               && trimmed[0] == '"'
               && trimmed[^1] == '"'
               && uint.TryParse(trimmed.AsSpan(1, trimmed.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out version);
    }
}
