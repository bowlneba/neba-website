namespace Neba.Website.Server.Tournaments.Portal.Samples;

/// <summary>Made-up squads and bowlers.</summary>
internal static class SampleSquads
{
    private static readonly int[] BowlerCounts = [42, 58, 31];

    public static IReadOnlyList<PortalSquad> All { get; } =
        [
            new() { Id = "1", Number = 1, StartsAt = new DateTime(2027, 1, 16, 10, 0, 0, DateTimeKind.Unspecified) },
            new() { Id = "2", Number = 2, StartsAt = new DateTime(2027, 1, 16, 14, 0, 0, DateTimeKind.Unspecified) },
            new() { Id = "3", Number = 3, StartsAt = new DateTime(2027, 1, 17, 9, 0, 0, DateTimeKind.Unspecified) },
        ];

    public static int BowlersIn(PortalSquad squad) => BowlerCounts[squad.Number - 1];
}
