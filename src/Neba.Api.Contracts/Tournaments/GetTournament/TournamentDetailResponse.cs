namespace Neba.Api.Contracts.Tournaments.GetTournament;

/// <summary>
/// Full details for a tournament, including schedule, entry info, sponsors, oil patterns, and results.
/// </summary>
public sealed record TournamentDetailResponse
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
    /// The season description this tournament belongs to.
    /// </summary>
    public required string Season { get; init; }

    /// <summary>
    /// Date the first qualifying squad is held.
    /// </summary>
    public required DateOnly StartDate { get; init; }

    /// <summary>
    /// Date the final round concludes; equals StartDate for single-day events.
    /// </summary>
    public required DateOnly EndDate { get; init; }

    /// <summary>
    /// Whether the tournament counts toward season-long stats and awards.
    /// </summary>
    public required bool StatsEligible { get; init; }

    /// <summary>
    /// Current lifecycle status of the tournament ("Scheduled", "Completed", "Truncated", "Cancelled").
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Whether this tournament counts toward a NEBA title.
    /// </summary>
    public required bool TitleEligible { get; init; }

    /// <summary>
    /// Format category of the tournament (e.g., "Singles", "Doubles").
    /// </summary>
    public required string TournamentType { get; init; }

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
    /// Total entries in the tournament; null for upcoming events or if not tracked.
    /// </summary>
    public int? EntryCount { get; init; }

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
    /// Raw storage fields for the tournament logo, for use in editing; only populated when the
    /// caller holds a tournament management permission.
    /// </summary>
    public string? LogoContainer { get; init; }

    /// <summary>
    /// Raw storage path for the tournament logo, for use in editing; only populated when the
    /// caller holds a tournament management permission.
    /// </summary>
    public string? LogoPath { get; init; }

    /// <summary>
    /// MIME content type of the tournament logo, for use in editing; only populated when the
    /// caller holds a tournament management permission.
    /// </summary>
    public string? LogoContentType { get; init; }

    /// <summary>
    /// Size, in bytes, of the tournament logo, for use in editing; only populated when the
    /// caller holds a tournament management permission.
    /// </summary>
    public long? LogoSizeInBytes { get; init; }

    /// <summary>
    /// Host bowling center; null until confirmed.
    /// </summary>
    public TournamentDetailBowlingCenterResponse? BowlingCenter { get; init; }

    /// <summary>
    /// Sponsors associated with this tournament.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailSponsorResponse> Sponsors { get; init; } = [];

    /// <summary>
    /// Oil patterns used in this tournament, including which rounds each applies to.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailOilPatternResponse> OilPatterns { get; init; } = [];

    /// <summary>
    /// Whether a pattern is chosen. True when the pattern is revealed, or the caller manages tournaments; otherwise
    /// false, so the public cannot tell.
    /// </summary>
    public required bool HasOilPattern { get; init; }

    /// <summary>
    /// Whether the tournament has a finals cut rule but no finals ratio, so there will be no at-large cut.
    /// </summary>
    /// <example>false</example>
    public bool MissingFinalsRatio { get; init; }

    /// <summary>
    /// Date/time at which full oil pattern details become public; null if there's no restriction
    /// or the caller isn't authenticated.
    /// </summary>
    public DateTimeOffset? OilPatternRevealDateTime { get; init; }

    /// <summary>
    /// The previous (last year's) tournament's ID; null when there is none.
    /// </summary>
    public string? PreviousTournamentId { get; init; }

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

    /// <summary>The Series this tournament is a Stage of, or null.</summary>
    public TournamentSeriesResponse? Series { get; init; }

    /// <summary>
    /// Per-bowler results ordered by place (nulls last) then bowler name; empty for upcoming or data-unavailable tournaments.
    /// </summary>
    public IReadOnlyCollection<TournamentResultResponse> Results { get; init; } = [];

    /// <summary>
    /// Published articles associated with this tournament; empty when none exist.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailArticleResponse> Articles { get; init; } = [];

    /// <summary>Side prize funds, ordered by name.</summary>
    public required IReadOnlyCollection<TournamentSidePrizeFundResponse> SidePrizeFunds { get; init; }
}
