using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListDataFactory
{
    public const string ValidTournamentName = "Sample Open";
    public static readonly DateOnly ValidDate = new(2026, 10, 4);

    internal static PrizeListBowler Bowler(string firstName = "Pat", string lastName = "Sample", string? usbcId = null)
        => new(NameFactory.Create(firstName, lastName), null, null, usbcId);

    internal static PrizeListData Create(
        TournamentType? tournamentType = null,
        IReadOnlyList<PrizeListResult>? results = null,
        IReadOnlyDictionary<BowlerId, PrizeListBowler>? bowlers = null,
        bool titleEligible = true,
        IReadOnlyDictionary<BowlerId, PinTotal>? pinTotals = null,
        IReadOnlyList<QualifyingPerformance>? order = null,
        IReadOnlyDictionary<BowlerId, string>? sideCutNames = null,
        TournamentStatus? status = null,
        TournamentId? tournamentId = null,
        IReadOnlyList<PrizeListSavedFund>? funds = null)
    {
        var listed = results ?? [];

        return new(
            tournamentId ?? TournamentId.New(),
            ValidTournamentName,
            "Sample Lanes",
            ValidDate,
            ValidDate,
            tournamentType ?? TournamentType.Singles,
            status ?? TournamentStatus.Completed,
            SidePrizeFactsFactory.ValidResultsRecordedAt,
            titleEligible,
            40,
            8,
            ["House Shot, 40 ft"],
            pinTotals ?? new Dictionary<BowlerId, PinTotal>(),
            listed,
            bowlers ?? listed.ToDictionary(r => r.BowlerId, _ => Bowler()),
            listed.Select(r => r.BowlerId).ToHashSet(),
            new HashSet<BowlerId>(),
            SuggestionInputFactory.Create(tournamentType, order, sideCutNames: sideCutNames),
            null,
            null,
            null,
            null,
            null,
            new Dictionary<BowlerId, HeldEntry>(),
            funds ?? []);
    }
}