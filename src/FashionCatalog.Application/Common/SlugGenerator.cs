using System.Globalization;
using System.Text;

namespace FashionCatalog.Application.Common;

/// <summary>Builds URL slugs from names, including Vietnamese: "Áo sơ mi Oxford trắng" -> "ao-so-mi-oxford-trang".</summary>
public static class SlugGenerator
{
    public static string Generate(string text, int maxLength)
    {
        // FormD splits "á" into "a" + an accent mark, so the marks can be dropped.
        // "đ" is a separate letter (not a + mark), so it is replaced by hand.
        var decomposed = text.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);

        var slug = new StringBuilder(decomposed.Length);
        var lastWasDash = true; // avoids a leading dash
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsAsciiLetterOrDigit(character))
            {
                slug.Append(char.ToLowerInvariant(character));
                lastWasDash = false;
            }
            else if (!lastWasDash)
            {
                slug.Append('-'); // spaces and punctuation become one dash
                lastWasDash = true;
            }
        }

        var result = slug.ToString();
        if (result.Length > maxLength)
        {
            result = result[..maxLength];
        }

        return result.Trim('-');
    }
}
