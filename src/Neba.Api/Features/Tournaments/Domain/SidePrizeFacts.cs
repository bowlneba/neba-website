using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What the handler looked up for the aggregate to judge.</summary>
internal sealed record SidePrizeFacts(
    TournamentType TournamentType,
    TournamentStatus Status,
    DateTimeOffset? ResultsRecordedAt,
    DateOnly EndDate,
    bool TitleEligible,
    IReadOnlySet<BowlerId> BowlerIds,
    IReadOnlySet<BowlerId> FirstPlaceIds,
    IReadOnlySet<BowlerId> UnusedEntryHolderIds,
    IReadOnlyDictionary<BowlerId, DateOnly?> DatesOfBirth);
