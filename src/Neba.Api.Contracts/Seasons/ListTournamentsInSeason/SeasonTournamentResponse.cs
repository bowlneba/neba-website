using Neba.Api.Contracts.Tournaments;

namespace Neba.Api.Contracts.Seasons.ListTournamentsInSeason;

/// <summary>
/// Summary details for a tournament returned by the list tournaments in season endpoint.
/// </summary>
public sealed record SeasonTournamentResponse
{
    /// <summary>
    /// The unique tournament identifier as a ULID string.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Publicly displayed tournament name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Date the first qualifying squad is held.
    /// </summary>
    public required DateOnly StartDate { get; init; }

    /// <summary>
    /// Date the final round concludes; equals StartDate for single-day events.
    /// </summary>
    public required DateOnly EndDate { get; init; }

    /// <summary>
    /// Format category of the tournament (e.g., "Singles", "Doubles").
    /// </summary>
    public required string TournamentType { get; init; }

    /// <summary>
    /// Current lifecycle status of the tournament ("Scheduled", "Completed", "Truncated", "Cancelled").
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Whether this tournament counts toward a NEBA title.
    /// </summary>
    public required bool TitleEligible { get; init; }

    /// <summary>
    /// True when the tournament counts toward season stats.
    /// </summary>
    /// <example>true</example>
    public required bool StatsEligible { get; init; }

    /// <summary>
    /// Per-bowler entry fee in USD; null if not set.
    /// </summary>
    public decimal? EntryFee { get; init; }

    /// <summary>
    /// External URL for online registration; null if not available.
    /// </summary>
    public Uri? RegistrationUrl { get; init; }

    /// <summary>
    /// Total added money in USD (sponsor money plus NEBA added money); null if none.
    /// </summary>
    public decimal? AddedMoney { get; init; }

    /// <summary>
    /// Sponsor-contributed portion of added money in USD; null if none.
    /// </summary>
    public decimal? SponsorMoney { get; init; }

    /// <summary>
    /// Amount NEBA itself contributed to the prize fund in USD, independent of sponsors.
    /// </summary>
    public decimal NebaAddedMoney { get; init; }

    /// <summary>
    /// Current reservation count; null until tracking begins.
    /// </summary>
    public int? Reservations { get; init; }

    /// <summary>
    /// Pattern length bucket label; null until set.
    /// </summary>
    public string? PatternLengthCategory { get; init; }

    /// <summary>
    /// Pattern ratio category; null until set.
    /// </summary>
    public string? PatternRatioCategory { get; init; }

    /// <summary>
    /// URL to the tournament logo image; null when unavailable.
    /// </summary>
    public Uri? LogoUrl { get; init; }

    /// <summary>
    /// Display names of the winning bowler(s); empty for pending or upcoming events.
    /// </summary>
    public IReadOnlyCollection<string> Winners { get; init; } = [];

    /// <summary>
    /// Bowlers per entry: 1 for singles-style formats, 2 for doubles, 3 for trios, 5 for baker.
    /// </summary>
    public int TeamSize { get; init; } = 1;

    /// <summary>
    /// Teams that may bowl together as this tournament's defending champions; empty when there is no previous
    /// tournament or it has no results.
    /// </summary>
    public IReadOnlyCollection<DefendingTeamResponse> DefendingChampions { get; init; } = [];

    /// <summary>
    /// Id of the tournament that names this one as its previous tournament; null when none does. A tournament
    /// can be the previous tournament of one other tournament only.
    /// </summary>
    public string? NextTournamentId { get; init; }

    /// <summary>The Series this tournament is a Stage of, or null.</summary>
    public TournamentSeriesResponse? Series { get; init; }

    /// <summary>
    /// Host bowling center; null until confirmed.
    /// </summary>
    public TournamentBowlingCenterResponse? BowlingCenter { get; init; }

    /// <summary>
    /// Sponsors associated with this tournament.
    /// </summary>
    public IReadOnlyCollection<TournamentSponsorResponse> Sponsors { get; init; } = [];

    /// <summary>
    /// Oil patterns used in this tournament, including which rounds each applies to.
    /// </summary>
    public IReadOnlyCollection<TournamentOilPatternResponse> OilPatterns { get; init; } = [];

    /// <summary>
    /// Date/time at which full oil pattern details become public; null if there's no restriction
    /// or the caller isn't authenticated.
    /// </summary>
    public DateTimeOffset? OilPatternRevealDateTime { get; init; }

    /// <summary>Side prize funds, ordered by name.</summary>
    public required IReadOnlyCollection<SeasonTournamentSidePrizeFundResponse> SidePrizeFunds { get; init; }
}
