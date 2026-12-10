using System.Text.RegularExpressions;

namespace Neba.Api.Features.Bowlers.Domain;

internal static partial class BowlerIdFormat
{
    // Ulid.TryParse accepts any 26 characters (docs/learnings/backend.md), so the pattern does the checking.
    public static bool IsUlid(string? value)
        => value is not null && UlidRegex().IsMatch(value);

    [GeneratedRegex(@"\A[0-7][0-9A-HJKMNP-TV-Z]{25}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UlidRegex();
}