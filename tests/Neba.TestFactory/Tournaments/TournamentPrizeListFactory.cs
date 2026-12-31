using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class TournamentPrizeListFactory
{
    public static readonly DateTimeOffset ValidSavedAtUtc = new(2026, 10, 6, 15, 0, 0, TimeSpan.Zero);

    public static TournamentPrizeList Create(TournamentId? tournamentId = null)
        => TournamentPrizeList.Create(tournamentId ?? TournamentId.New());

    /// <summary>A saved singles list with the given prizes; every winner is one of the tournament's bowlers.</summary>
    internal static TournamentPrizeList CreateSaved(
        IReadOnlyCollection<SidePrizeDefinition> prizes,
        TournamentId? tournamentId = null,
        decimal? highSideCutTotal = null,
        TournamentType? tournamentType = null,
        DateTimeOffset? savedAtUtc = null)
    {
        var list = Create(tournamentId);
        var winners = prizes.Select(p => p.BowlerId).ToHashSet();
        var saved = list.ReplaceSidePrizes(
            prizes,
            highSideCutTotal,
            SidePrizeFactsFactory.Create(tournamentType, bowlerIds: winners, firstPlaceIds: winners),
            savedAtUtc ?? ValidSavedAtUtc);

        return saved.IsError
            ? throw new InvalidOperationException($"Failed to save prize list: {saved.Errors[0].Description}")
            : list;
    }
}
