using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.Calculation;

internal interface ISoftwareStatsSource
{
    /// <summary>Everything stats can still read from the Software, keyed by website ids.</summary>
    Task<SoftwareStats> ReadAsync(Season season, IReadOnlyCollection<BowlerId> resultBowlers, CancellationToken ct);
}

internal sealed record SoftwareMatchPlayRow(MatchPlayRow Row, bool IsRoundRobin);

// A Software bowler or tournament with no website record has a placeholder id, one for each Software id.
// UnmappedBowlers maps the bowler placeholders to their Software ids, so they are never saved.
internal sealed record SoftwareStats(
    IReadOnlyCollection<SeasonTournament> Tournaments,
    IReadOnlyCollection<QualifyingRow> Qualifying,
    IReadOnlyCollection<SoftwareMatchPlayRow> MatchPlay,
    IReadOnlyDictionary<(BowlerId, TournamentId), int?> SideCuts,
    IReadOnlyCollection<BowlerFacts> Bowlers,
    IReadOnlyCollection<CreditRow> Credits,
    IReadOnlyCollection<CupResultRow> CupResults,
    IReadOnlyDictionary<BowlerId, int> UnmappedBowlers,
    IReadOnlySet<BowlerId> LinkedBowlers,
    int SideCutRows);
