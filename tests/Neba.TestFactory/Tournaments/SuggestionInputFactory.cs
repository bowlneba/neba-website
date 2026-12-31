using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SuggestionInputFactory
{
    internal static QualifyingPerformance Performance(BowlerId bowlerId, int total)
        => new(Ulid.Parse(bowlerId.ToString(), System.Globalization.CultureInfo.InvariantCulture), total,
            [total / 5], 0, new SquadId("01000000000000000000000001"));

    internal static SuggestionInput Create(
        TournamentType? tournamentType = null,
        IReadOnlyList<QualifyingPerformance>? order = null,
        IReadOnlyList<SuggestionResult>? results = null,
        IReadOnlySet<BowlerId>? finalistIds = null,
        IReadOnlySet<BowlerId>? sideCutOnlyIds = null,
        IReadOnlyDictionary<BowlerId, string>? sideCutNames = null,
        bool titleEligible = false,
        IReadOnlySet<BowlerId>? cashTitleIds = null,
        decimal? titleCashAmount = null,
        IReadOnlyCollection<SidePrizeDefinition>? saved = null)
        => new(
            tournamentType ?? TournamentType.Singles,
            order ?? [],
            results ?? [],
            finalistIds ?? new HashSet<BowlerId>(),
            sideCutOnlyIds ?? new HashSet<BowlerId>(),
            sideCutNames ?? new Dictionary<BowlerId, string>(),
            titleEligible,
            cashTitleIds ?? new HashSet<BowlerId>(),
            titleCashAmount,
            saved);
}
