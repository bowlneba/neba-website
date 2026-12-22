namespace Neba.Website.Server.Tournaments.Portal.Samples;

/// <summary>Made-up squads and bowlers.</summary>
internal static class SampleSquads
{
    private static readonly string[] FirstNames =
        ["Dana", "Lee", "Morgan", "Chris", "Pat", "Alex", "Jamie", "Robin", "Casey", "Terry", "Jordan"];

    private static readonly string[] LastNames =
        ["Abbott", "Burke", "Costa", "Dunn", "Ellis", "Foley", "Grant", "Hale", "Irving", "Joyce", "Keane", "Lowell", "Marsh"];

    private static readonly int[] BowlerCounts = [42, 58, 31];

    public static IReadOnlyList<PortalSquad> All { get; } =
        [
            new() { Id = "1", Number = 1, StartsAt = new DateTime(2027, 1, 16, 10, 0, 0, DateTimeKind.Unspecified) },
            new() { Id = "2", Number = 2, StartsAt = new DateTime(2027, 1, 16, 14, 0, 0, DateTimeKind.Unspecified) },
            new() { Id = "3", Number = 3, StartsAt = new DateTime(2027, 1, 17, 9, 0, 0, DateTimeKind.Unspecified) },
        ];

    public static int BowlersIn(PortalSquad squad) => BowlerCounts[squad.Number - 1];

    /// <summary>The squad's lane pairs: spots A and B on the odd lane, C and D on the even one. Null is an open spot.</summary>
    public static IReadOnlyList<IReadOnlyDictionary<char, string?>> PairsIn(PortalSquad squad)
    {
        var bowlers = BowlersIn(squad);
        var pairs = (bowlers + 3) / 4;

        // One bowler on every lane before a second on any, so a short squad leaves B and D open.
        return [.. Enumerable.Range(0, pairs).Select(pair => new Dictionary<char, string?>
        {
            ['A'] = NameOf(pair),
            ['C'] = NameOf(pairs + pair),
            ['B'] = NameOf((pairs * 2) + pair),
            ['D'] = NameOf((pairs * 3) + pair),
        })];

        string? NameOf(int bowler) => bowler < bowlers
            ? $"{FirstNames[((bowler * 7) + squad.Number) % FirstNames.Length]} {LastNames[((bowler * 5) + (squad.Number * 3)) % LastNames.Length]}"
            : null;
    }
}