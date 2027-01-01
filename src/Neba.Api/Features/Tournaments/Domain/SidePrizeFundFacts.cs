using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What a side prize fund needs to know about its tournament.</summary>
public sealed record SidePrizeFundFacts(
    TournamentType TournamentType, TournamentStatus Status, DateTimeOffset? ResultsRecordedAt,
    DateOnly StartDate, DateOnly EndDate, IReadOnlyDictionary<BowlerId, SidePrizeFundBowler> Bowlers);
