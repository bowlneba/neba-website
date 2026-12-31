namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Whether a title gives the Tournament of Champions entry or cash.</summary>
internal static class ChampionsEntry
{
    /// <summary>
    /// The titles that hold an entry for the next Tournament of Champions: from the last one held (its winner
    /// included) up to, not including, <paramref name="before"/>.
    /// </summary>
    public static bool HoldsEntry(IEnumerable<NebaTitle> titles, DateOnly? previousChampionsEnd, DateOnly before)
        => titles.Any(t => t.EndDate < before
            && (previousChampionsEnd is not { } since || t.EndDate >= since));

    /// <summary>A further title before the event pays cash. A Champions title never does: it pays the one after.</summary>
    public static bool PaysCash(
        TournamentType type, IEnumerable<NebaTitle> titles, DateOnly? previousChampionsEnd, DateOnly endDate)
        => type != TournamentType.TournamentOfChampions && HoldsEntry(titles, previousChampionsEnd, endDate);
}
