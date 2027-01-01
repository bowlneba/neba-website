using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.GetTournament;

/// <summary>
/// Detailed information about a tournament, including its name, season, dates, format, entry fee, registration URL, host bowling center, sponsors, prize money, reservation count, oil pattern details, logo information, and winners.
/// </summary>
public sealed record TournamentDetailDto
{
    /// <summary>
    /// Unique tournament identifier.
    /// </summary>
    public required TournamentId Id { get; init; }

    /// <summary>
    /// Publicly displayed tournament name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Season this tournament belongs to.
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
    /// Whether the tournament is eligible for season-long stats and awards (typically false for non-standard events like match play or special formats).
    /// </summary>
    public required bool StatsEligible { get; init; }

    /// <summary>
    /// Current lifecycle status of the tournament.
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Whether this tournament counts toward a NEBA title.
    /// </summary>
    public required bool TitleEligible { get; init; }

    /// <summary>
    /// Format category of the tournament.
    /// </summary>
    public required string TournamentType { get; init; }

    /// <summary>
    /// Per-bowler entry fee in USD; null if not set.
    /// </summary>
    public required decimal? EntryFee { get; init; }

    /// <summary>
    /// External URL for online registration.
    /// </summary>
    public required Uri? RegistrationUrl { get; init; }

    /// <summary>
    /// Host bowling center; null until confirmed.
    /// </summary>
    public required TournamentDetailBowlingCenterDto? BowlingCenter { get; init; }

    /// <summary>
    /// Sponsors associated with this tournament.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailSponsorDto> Sponsors { get; init; } = [];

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
    /// Oil pattern details; null until published.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailOilPatternDto> OilPatterns { get; init; } = [];

    /// <summary>
    /// Whether a pattern is chosen. True when the pattern is revealed, or the caller manages tournaments; otherwise
    /// false, so the public cannot tell.
    /// </summary>
    public required bool HasOilPattern { get; init; }

    /// <summary>
    /// Whether the tournament has a finals cut rule but no finals ratio, so there will be no at-large cut.
    /// </summary>
    public required bool MissingFinalsRatio { get; init; }

    /// <summary>
    /// Date/time at which full oil pattern details become public; null if there's no restriction
    /// or the caller isn't authenticated (unauthenticated callers don't see that a reveal date exists).
    /// </summary>
    public DateTimeOffset? OilPatternRevealDateTime { get; init; }

    /// <summary>
    /// URL to the tournament logo image; null when unavailable.
    /// </summary>
    public Uri? LogoUrl { get; init; }

    /// <summary>
    /// The previous (last year's) tournament; null when there is none. Used by the edit form.
    /// </summary>
    public TournamentId? PreviousTournamentId { get; init; }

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
    /// Names of the winning bowler(s); empty for pending/upcoming events.
    /// </summary>
    public IReadOnlyCollection<Name> Winners { get; init; } = [];

    /// <summary>
    /// Bowlers per entry: 1 for singles-style formats, 2 for doubles, 3 for trios, 5 for baker.
    /// </summary>
    public int TeamSize { get; init; } = 1;

    /// <summary>
    /// Teams that may bowl together as this tournament's defending champions; empty when there is no previous
    /// tournament or it has no results.
    /// </summary>
    public IReadOnlyCollection<DefendingTeamDto> DefendingChampions { get; init; } = [];

    /// <summary>The Series this tournament is a Stage of, or null.</summary>
    public TournamentSeriesDto? Series { get; init; }

    /// <summary>
    /// Results for bowlers in this tournament; empty for pending/upcoming events.
    /// </summary>
    public IReadOnlyCollection<TournamentResultDto> Results { get; init; } = [];

    /// <summary>
    /// Total number of entries in the tournament; null for pending/upcoming events or if not tracked.
    /// </summary>
    public int? EntryCount { get; init; }

    /// <summary>
    /// Published articles associated with this tournament; empty when none exist.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailArticleDto> Articles { get; init; } = [];

    /// <summary>Side prize funds, ordered by name.</summary>
    public IReadOnlyCollection<TournamentSidePrizeFundDto> SidePrizeFunds { get; init; } = [];
}
