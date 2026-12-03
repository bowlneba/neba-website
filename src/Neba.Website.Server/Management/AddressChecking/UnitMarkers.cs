using System.Text.RegularExpressions;

namespace Neba.Website.Server.Management.AddressChecking;

internal static partial class UnitMarkers
{
    private static readonly HashSet<string> Markers = new(["apt", "unit", "#", "suite", "bldg", "lot"], StringComparer.OrdinalIgnoreCase);

    /// <summary>The typed street has a unit marker that the match's street lacks.</summary>
    public static bool IsMissingFromMatch(string typedStreet, string matchStreet)
    {
        var inMatch = Find(matchStreet);

        return Find(typedStreet).Any(marker => !inMatch.Contains(marker));
    }

    private static HashSet<string> Find(string street)
        => new(Words().Matches(street).Select(word => word.Value).Where(Markers.Contains), StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"[\p{L}\p{N}]+|#")]
    private static partial Regex Words();
}
