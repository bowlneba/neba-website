using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFactsFactory
{
    public static readonly DateTimeOffset ValidResultsRecordedAt = new(2026, 10, 5, 12, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly ValidEndDate = new(2026, 10, 4);

    internal static SidePrizeFacts Create(
        TournamentType? tournamentType = null,
        TournamentStatus? status = null,
        DateTimeOffset? resultsRecordedAt = null,
        DateOnly? endDate = null,
        bool titleEligible = true,
        IReadOnlySet<BowlerId>? bowlerIds = null,
        IReadOnlySet<BowlerId>? firstPlaceIds = null,
        IReadOnlySet<BowlerId>? unusedEntryHolderIds = null,
        IReadOnlyDictionary<BowlerId, DateOnly?>? datesOfBirth = null)
        => new(
            tournamentType ?? TournamentType.Singles,
            status ?? TournamentStatus.Completed,
            resultsRecordedAt ?? ValidResultsRecordedAt,
            endDate ?? ValidEndDate,
            titleEligible,
            bowlerIds ?? new HashSet<BowlerId>(),
            firstPlaceIds ?? new HashSet<BowlerId>(),
            unusedEntryHolderIds ?? new HashSet<BowlerId>(),
            datesOfBirth ?? new Dictionary<BowlerId, DateOnly?>());
}
