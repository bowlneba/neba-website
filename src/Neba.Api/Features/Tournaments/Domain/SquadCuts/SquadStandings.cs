namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

internal sealed record SquadStandings(
    SquadId SquadId,
    int Entries,
    int? GamesPerSquad,
    int? Spots,
    int? Advancing,
    int? CutScore,
    IReadOnlyList<Standing> Finished,
    IReadOnlyList<Standing> DidNotFinish)
{
    /// <summary>
    /// Nobody has every game yet. The calculator then lists everyone as finished, in order of pins so far.
    /// </summary>
    public bool IsPartlyImported
        => GamesPerSquad is { } needed && Finished.Count > 0 && Finished.All(s => s.Games.Count < needed);

    /// <summary>How many finishers print above the cut line; null when there is no line.</summary>
    public int? RowsAboveCut
    {
        get
        {
            var last = CutScore is null ? -1 : Finished.ToList().FindLastIndex(s => s.Advances);
            return last < 0 ? null : last + 1;
        }
    }
}