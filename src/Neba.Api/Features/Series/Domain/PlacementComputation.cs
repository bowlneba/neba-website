using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Series.Domain;

internal static class PlacementComputation
{
    private const int NoPlace = int.MaxValue;

    // Match play bowlers rank first: by the round they went out in (champion first), then the score of that match. Others
    // who bowled follow by Place, and those with no real Place (below 1) by highest qualifying block, then its high game.
    // Bowlers who did not bowl come last, by last then first name. Remaining ties fall back to Place, then BowlerId.
    // Positions are unique. With a Finale the first FinalistCount positions are finalists; without one IsFinalist is null.
    public static StageComputation Compute(
        IReadOnlyCollection<BowlerId> field,
        StageTournamentResults tournament,
        PlacementPlay play,
        IReadOnlyDictionary<BowlerId, BowlerSortName> names,
        int? finalistCount)
    {
        var placeByBowler = tournament.Results.ToDictionary(row => row.BowlerId, row => row.Place);

        int PlaceOf(BowlerId bowler)
            => placeByBowler.TryGetValue(bowler, out var place) && place > 0 ? place : NoPlace;

        bool Bowled(BowlerId bowler)
            => play.MatchPlay.ContainsKey(bowler) || placeByBowler.ContainsKey(bowler) || play.Blocks.ContainsKey(bowler);

        var matchPlay = field.Where(play.MatchPlay.ContainsKey)
            .OrderBy(bowler => play.MatchPlay[bowler].Round)
            .ThenByDescending(bowler => play.MatchPlay[bowler].Score) // no score sorts last
            .ThenBy(PlaceOf)
            .ThenBy(bowler => bowler);

        // The block only separates bowlers with no Place; those with one tie on 0.
        var others = field.Where(bowler => !play.MatchPlay.ContainsKey(bowler) && Bowled(bowler))
            .OrderBy(PlaceOf)
            .ThenByDescending(bowler => PlaceOf(bowler) == NoPlace ? play.Blocks.GetValueOrDefault(bowler)?.Score ?? -1 : 0)
            .ThenByDescending(bowler => PlaceOf(bowler) == NoPlace ? play.Blocks.GetValueOrDefault(bowler)?.HighGame ?? -1 : 0)
            .ThenBy(bowler => bowler);

        var absent = field.Where(bowler => !Bowled(bowler))
            .OrderBy(bowler => names.TryGetValue(bowler, out var name) ? name.LastName : string.Empty, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(bowler => names.TryGetValue(bowler, out var name) ? name.FirstName : string.Empty, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(bowler => bowler);

        var ranked = matchPlay.Concat(others).Concat(absent)
            .Select((bowler, index) => new PositionDraft(
                bowler, index + 1, Bowled(bowler), finalistCount is { } n ? index + 1 <= n : (bool?)null))
            .ToList();

        return new StageComputation { Positions = ranked };
    }
}
