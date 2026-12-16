using System.Collections.Frozen;
using System.Globalization;
using System.Text;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Writes a legal name in the characters TaxBandits takes: first and last name only.
/// </summary>
internal static class TaxBanditsName
{
    public const int MaxLength = 40;
    private static readonly FrozenDictionary<char, string> Letters = new Dictionary<char, string>
    {
        ['Ø'] = "O",
        ['ø'] = "o",
        ['Ł'] = "L",
        ['ł'] = "l",
        ['Đ'] = "D",
        ['đ'] = "d",
        ['Ð'] = "D",
        ['ð'] = "d",
        ['Æ'] = "AE",
        ['æ'] = "ae",
        ['Œ'] = "OE",
        ['œ'] = "oe",
        ['ß'] = "ss",
        ['Þ'] = "TH",
        ['þ'] = "th",
        ['‐'] = "-",
        ['‑'] = "-",
    }.ToFrozenDictionary();

    private const string Dropped = "'’‘ʼ`.";

    /// <summary>First and last name joined, as TIN matching takes them.</summary>
    public static bool TryFormat(Name name, out string formatted)
    {
        formatted = string.Empty;
        if (!TryFormatParts(name, out var first, out var last)) return false;

        // That TaxBandits takes spaces is unconfirmed; the sandbox checkout settles it.
        var full = $"{first} {last}";
        if (full.Length > MaxLength) return false;       // never cut a name short

        formatted = full;
        return true;
    }

    /// <summary>First and last name apart, as a return takes them. Lengths are the caller's to check.</summary>
    public static bool TryFormatParts(Name name, out string first, out string last)
    {
        last = string.Empty;

        return TryClean(name.FirstName, out first) && TryClean(name.LastName, out last);
    }

    private static bool TryClean(string value, out string cleaned)
    {
        var result = new StringBuilder();
        foreach (var c in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || Dropped.Contains(c, StringComparison.Ordinal)) continue;
            if (Letters.TryGetValue(c, out var replacement))
            {
                result.Append(replacement);
            }
            else if (char.IsAsciiLetter(c) || c is '-' or '&')
            {
                result.Append(c);
            }
            else if (char.IsWhiteSpace(c))
            {
                result.Append(' ');
            }
            else
            {
                cleaned = string.Empty;
                return false;
            }
        }

        cleaned = string.Join(' ', result.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return cleaned.Length > 0;
    }
}