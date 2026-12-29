using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Stats;

internal static class SoftwareStatsFactory
{
    public const int ValidSideCutRows = 0;

    public static SoftwareStats Create(
        IReadOnlyCollection<SeasonTournament>? tournaments = null,
        IReadOnlyCollection<QualifyingRow>? qualifying = null,
        IReadOnlyCollection<SoftwareMatchPlayRow>? matchPlay = null,
        IReadOnlyDictionary<(BowlerId, TournamentId), int?>? sideCuts = null,
        IReadOnlyCollection<BowlerFacts>? bowlers = null,
        IReadOnlyCollection<CreditRow>? credits = null,
        IReadOnlyCollection<CupResultRow>? cupResults = null,
        IReadOnlyDictionary<BowlerId, int>? unmappedBowlers = null,
        IReadOnlySet<BowlerId>? linkedBowlers = null,
        int? sideCutRows = null)
        => new(
            tournaments ?? [],
            qualifying ?? [],
            matchPlay ?? [],
            sideCuts ?? new Dictionary<(BowlerId, TournamentId), int?>(),
            bowlers ?? [],
            credits ?? [],
            cupResults ?? [],
            unmappedBowlers ?? new Dictionary<BowlerId, int>(),
            linkedBowlers ?? new HashSet<BowlerId>(),
            sideCutRows ?? ValidSideCutRows);

    public static IReadOnlyCollection<SoftwareStats> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(i => Create(
            tournaments: SeasonTournamentFactory.Bogus(2, seed + i),
            sideCutRows: i))];
}