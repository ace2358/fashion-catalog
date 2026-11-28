namespace FashionCatalog.Application.Features.Images;

/// <summary>
/// Detects the real file type from its first bytes ("magic bytes"). The file name and Content-Type come from
/// the client and can lie (e.g. "photo.jpg" that is really an .exe or an HTML page); the bytes cannot.
/// </summary>
internal static class ImageFileType
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Returns ".jpg", ".png" or ".webp", or null if the bytes are none of these.</summary>
    public static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(Jpeg))
        {
            return ".jpg";
        }

        if (header.StartsWith(Png))
        {
            return ".png";
        }

        // WebP: "RIFF" + 4 bytes of size + "WEBP".
        if (header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }
}
