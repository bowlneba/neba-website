using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Stats.Calculation;

internal interface ISoftwareStatsSource
{
    /// <summary>Everything stats can still read from the Software, keyed by website ids.</summary>
    Task<SoftwareStats> ReadAsync(Season season, IReadOnlyCollection<BowlerId> websiteBowlers, CancellationToken ct);
}

internal sealed record SoftwareMatchPlayRow(MatchPlayRow Row, bool IsRoundRobin);

// A Software bowler with no website record has a placeholder id. UnmappedBowlers maps the placeholders to their
// Software ids, so they are never saved.
internal sealed record SoftwareStats(
    IReadOnlyCollection<QualifyingRow> Qualifying,
    IReadOnlyCollection<SoftwareMatchPlayRow> MatchPlay,
    IReadOnlyCollection<CreditRow> Credits,
    IReadOnlyCollection<CupResultRow> CupResults,
    IReadOnlyDictionary<BowlerId, int> UnmappedBowlers);
