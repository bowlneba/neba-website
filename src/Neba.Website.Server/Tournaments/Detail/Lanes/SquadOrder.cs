namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>Works out which squad matters now. Plain functions, with the time passed in.</summary>
internal static class SquadOrder
{
    private static readonly TimeSpan ShowsBeforeStart = TimeSpan.FromHours(1);
    private static readonly TimeSpan LongestSquad = TimeSpan.FromHours(4);

    /// <summary>
    /// The last squad to start, until an hour before the next one. Before the first squad, the first one.
    /// </summary>
    public static T? Current<T>(IReadOnlyCollection<T> squads, Func<T, DateTimeOffset> startsAt, DateTimeOffset now)
        where T : class
        => squads.OrderBy(startsAt).LastOrDefault(squad => startsAt(squad) - ShowsBeforeStart <= now)
            ?? squads.MinBy(startsAt);

    public static LaneSquadViewModel? Current(IReadOnlyList<LaneSquadViewModel> squads, DateTimeOffset now)
        => Current(squads, squad => squad.StartsAt, now);

    /// <summary>The current squad, then later ones, then earlier ones.</summary>
    public static IReadOnlyList<LaneSquadViewModel> Arrange(IReadOnlyList<LaneSquadViewModel> squads, DateTimeOffset now)
    {
        return Current(squads, now) is { } current
            ?
            [
                current,
                .. squads.Where(squad => squad != current && squad.StartsAt >= current.StartsAt).OrderBy(squad => squad.StartsAt),
                .. squads.Where(squad => squad.StartsAt < current.StartsAt).OrderBy(squad => squad.StartsAt)
            ]
            : [];
    }

    public static string Label(LaneSquadViewModel squad, IReadOnlyList<LaneSquadViewModel> squads, DateTimeOffset now)
    {
        if (squad.StartsAt <= now)
        {
            return squad == Current(squads, now) && now - squad.StartsAt < LongestSquad ? "Bowling now" : "Earlier";
        }

        // The next squad to start is "Up next" even while the one before it is still bowling.
        return squad.StartsAt == squads.Where(other => other.StartsAt > now).Min(other => other.StartsAt) ? "Up next" : "Later";
    }
}