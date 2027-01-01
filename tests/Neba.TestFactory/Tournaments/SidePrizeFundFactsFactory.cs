using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundFactsFactory
{
    public static readonly DateTimeOffset ValidResultsRecordedAt = new(2026, 10, 5, 12, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly ValidStartDate = new(2026, 10, 3);
    public static readonly DateOnly ValidEndDate = new(2026, 10, 4);

    internal static SidePrizeFundFacts Create(
        TournamentType? tournamentType = null,
        TournamentStatus? status = null,
        DateTimeOffset? resultsRecordedAt = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        IReadOnlyDictionary<BowlerId, SidePrizeFundBowler>? bowlers = null)
        => new(
            tournamentType ?? TournamentType.Singles,
            status ?? TournamentStatus.Completed,
            resultsRecordedAt ?? ValidResultsRecordedAt,
            startDate ?? ValidStartDate,
            endDate ?? ValidEndDate,
            bowlers ?? new Dictionary<BowlerId, SidePrizeFundBowler>());
}
