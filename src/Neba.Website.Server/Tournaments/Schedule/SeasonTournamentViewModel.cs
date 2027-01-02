using Humanizer;

using Neba.ServiceDefaults.Time;

namespace Neba.Website.Server.Tournaments.Schedule;

/// <summary>
/// Summary of a single tournament for display in the tournament schedule.
/// </summary>
public sealed record SeasonTournamentViewModel
{
    /// <summary>The Series this tournament is a Stage of, or null.</summary>
    public TournamentSeriesViewModel? Series { get; init; }

    /// <summary>Id of the tournament that names this one as its previous tournament, or null when none does.</summary>
    public string? NextTournamentId { get; init; }

    /// <summary>True when the tournament is a Stage of a Series.</summary>
    public bool IsSeriesStage => Series is not null;

    // ── Core ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Unique tournament identifier.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Publicly displayed tournament name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Season label, e.g. "2026" or "2020-21".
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
    /// Format category of the tournament (e.g., "Singles", "Doubles", "Senior / Women").
    /// </summary>
    public required string TournamentType { get; init; }

    /// <summary>
    /// Current lifecycle status of the tournament ("Scheduled", "Completed", "Truncated", "Cancelled").
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Whether this tournament counts toward a NEBA title. A Scheduled tournament hasn't run yet
    /// and hasn't been disqualified by anything, so it reads as eligible by default — the API's
    /// own <c>TitleEligible</c> flag only turns true at completion, so this is corrected for
    /// Scheduled tournaments at the mapping layer (see <c>TournamentApiService.MapToViewModel</c>)
    /// rather than trusting the raw API value here.
    /// </summary>
    public required bool TitleEligible { get; init; }

    /// <summary>
    /// Per-bowler entry fee in dollars, if applicable.
    /// </summary>
    public decimal? EntryFee { get; init; }

    /// <summary>
    /// External URL for online registration.
    /// </summary>
    public Uri? RegistrationUrl { get; init; }

    // ── Nullable – confirmed closer to event ─────────────────────────────────

    /// <summary>
    /// Name of the host bowling center.
    /// </summary>
    public string? BowlingCenterName { get; init; }

    /// <summary>
    /// City of the host bowling center.
    /// </summary>
    public string? BowlingCenterCity { get; init; }

    /// <summary>
    /// Primary sponsor name.
    /// </summary>
    public string? Sponsor { get; init; }

    /// <summary>
    /// URL to the tournament logo image; null when unavailable.
    /// </summary>
    public Uri? TournamentLogoUrl { get; init; }

    /// <summary>
    /// Total added money in USD (sponsor money plus NEBA added money).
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
    /// Number of entries received so far.
    /// </summary>
    public int? Entries { get; init; }

    /// <summary>
    /// Maximum number of entries allowed.
    /// </summary>
    public int? MaxEntries { get; init; }

    // ── Pattern ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Name of the oil pattern used (public portion only).
    /// </summary>
    public string? PatternName { get; init; }

    /// <summary>
    /// Pattern length in feet.
    /// </summary>
    public int? PatternLength { get; init; }

    /// <summary>
    /// Pattern ratio category (public portion only).
    /// </summary>
    public string? PatternLengthCategory { get; init; }

    // ── Past only ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Names of the winning bowler(s); empty when results are not yet available.
    /// </summary>
    public IReadOnlyCollection<string> Winners { get; init; } = [];

    // ── Teams ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Bowlers per entry: 1 for singles-style formats, 2 for doubles, 3 for trios, 5 for baker.
    /// </summary>
    public int TeamSize { get; init; } = 1;

    /// <summary>
    /// Teams that defend their title here; empty when there is no previous tournament.
    /// </summary>
    public IReadOnlyList<DefendingTeamViewModel> DefendingChampions { get; init; } = [];

    /// <summary>
    /// The tournament's side prize funds.
    /// </summary>
    public IReadOnlyList<SeasonTournamentSidePrizeFundViewModel> SidePrizeFunds { get; init; } = [];

    // ── Computed convenience ──────────────────────────────────────────────────

    /// <summary>
    /// True while the tournament has not run; the only state where defending champions show.
    /// </summary>
    public bool IsScheduled => Status == "Scheduled";

    /// <summary>
    /// True when the defending champions strip should render.
    /// </summary>
    public bool ShowDefendingChampions => IsScheduled && DefendingChampions.Count > 0;

    /// <summary>
    /// True when the "check team eligibility" link should render.
    /// </summary>
    public bool ShowTeamEligibilityLink => IsScheduled && TeamSize > 1;

    /// <summary>
    /// True when the tournament was held but didn't finish as planned.
    /// </summary>
    public bool IsTruncated => Status == "Truncated";

    /// <summary>
    /// True when no official NEBA event took place under this record.
    /// </summary>
    public bool IsCancelled => Status == "Cancelled";

    /// <summary>
    /// True when the tournament spans more than one day.
    /// </summary>
    public bool IsMultiDay => EndDate > StartDate;

    /// <summary>
    /// True when added money is greater than zero.
    /// </summary>
    public bool HasAddedMoney => AddedMoney is > 0;

    /// <summary>
    /// True when added money comes from more than one source (sponsors and NEBA), so a
    /// sponsor money / NEBA added money breakdown is worth showing beneath the total.
    /// </summary>
    public bool HasMultipleMoneySources => SponsorMoney is > 0 && NebaAddedMoney > 0;

    /// <summary>
    /// True when both entry count and cap are known.
    /// </summary>
    public bool HasCapacityData => Entries.HasValue && MaxEntries.HasValue;

    /// <summary>
    /// True when a host bowling center is assigned.
    /// </summary>
    public bool HasHost => BowlingCenterName is not null;

    /// <summary>
    /// True when a sponsor is assigned.
    /// </summary>
    public bool HasSponsor => Sponsor is not null;

    /// <summary>
    /// True when winner(s) have been recorded for this tournament.
    /// </summary>
    public bool HasWinners => Winners.Count > 0;

    /// <summary>
    /// True when the champion callout (trophy pill) should render. A tournament can have recorded
    /// winners without being title eligible (Truncated, or Completed under the format's minimum
    /// entries) - the winner(s) still get named in that case, just not with the champion trophy
    /// treatment.
    /// </summary>
    public bool ShowChampionBadge => HasWinners && TitleEligible;

    /// <summary>
    /// True when a registration URL is available.
    /// </summary>
    public bool CanRegister => RegistrationUrl is not null;

    /// <summary>
    /// Current registration state; null means registration has not opened yet.
    /// </summary>
    public RegistrationStatus? RegistrationStatus =>
        CanRegister ? Neba.Website.Server.Tournaments.Schedule.RegistrationStatus.Open : null;

    // The clock behind "today"; tests set it.
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>
    /// True when the event end date is before today.
    /// </summary>
    public bool IsPast => EndDate < NebaTime.Today(Clock);

    /// <summary>
    /// True when this entry belongs to the merged 2020-21 COVID season.
    /// </summary>
    public bool IsMergedSeason => Season == "2020-21";

    private int DaysFromToday => StartDate.DayNumber - NebaTime.Today(Clock).DayNumber;

    /// <summary>
    /// Whole days remaining until start (0 if today or past).
    /// </summary>
    public int DaysUntilStart =>
        Math.Max(0, DaysFromToday);

    /// <summary>
    /// True when start is within 21 days and has not passed.
    /// </summary>
    public bool IsUrgent =>
        DaysFromToday is >= 0 and <= 21;

    /// <summary>
    /// Short countdown text for the urgency tag: "Today", "Tomorrow", or "In 5 days".
    /// </summary>
    public string UrgencyLabel => DaysUntilStart switch
    {
        0 => "Today",
        1 => "Tomorrow",
        _ => "In " + "day".ToQuantity(DaysUntilStart, formatProvider: DisplayCulture.English),
    };

    /// <summary>
    /// Screen reader text for the urgency tag: "Starts today", "Starts tomorrow", or "Starts in 5 days".
    /// </summary>
    public string UrgencyAriaLabel => DaysUntilStart switch
    {
        0 => "Starts today",
        1 => "Starts tomorrow",
        _ => "Starts in " + "day".ToQuantity(DaysUntilStart, formatProvider: DisplayCulture.English),
    };

    /// <summary>
    /// Combined center name and city for display; null when host is unknown.
    /// </summary>
    public string? DisplayLocation
    {
        get
        {
            if (BowlingCenterName is null)
            {
                return null;
            }

            return BowlingCenterCity is null
                ? BowlingCenterName
                : $"{BowlingCenterName} · {BowlingCenterCity}";
        }
    }

    /// <summary>
    /// Label for the primary price display ("Added money" or "Entry fee").
    /// </summary>
    public string DisplayPriceLabel => HasAddedMoney ? "Added money" : "Entry fee";

    /// <summary>
    /// Primary price to display (added money takes precedence over entry fee).
    /// </summary>
    public decimal? DisplayPrice => HasAddedMoney ? AddedMoney : EntryFee;

    /// <summary>
    /// Formats the start/end date range for display.
    /// </summary>
    public string FormatDateRange()
    {
        if (!IsMultiDay)
        {
            return StartDate.ToString("MMM d, yyyy", System.Globalization.CultureInfo.CurrentCulture);
        }

        return StartDate.Month == EndDate.Month
            ? $"{StartDate.ToString("MMM d", System.Globalization.CultureInfo.CurrentCulture)}–{EndDate.ToString("d, yyyy", System.Globalization.CultureInfo.CurrentCulture)}"
            : $"{StartDate.ToString("MMM d", System.Globalization.CultureInfo.CurrentCulture)} – {EndDate.ToString("MMM d, yyyy", System.Globalization.CultureInfo.CurrentCulture)}";
    }

    /// <summary>
    /// Pattern descriptor for UI chips, preferring name + length and falling back to length category.
    /// </summary>
    public string? PatternDisplay
    {
        get
        {
            return PatternName is not null && PatternLength.HasValue
                ? PatternName + " · " + PatternLength.Value.ToString(System.Globalization.CultureInfo.CurrentCulture) + " ft"
                : PatternLengthCategory;
        }
    }

    /// <summary>
    /// Logo to display: the tournament's own logo when set, otherwise a format-specific
    /// default (e.g. a Doubles tournament falls back to the Doubles artwork, not the bare NEBA logo).
    /// </summary>
    public string DisplayLogoSrc => TournamentLogoUrl?.ToString() ?? DefaultLogoSrcFor(TournamentType);

    /// <summary>
    /// Format-specific default logo path used when a tournament has no logo of its own.
    /// </summary>
    internal static string DefaultLogoSrcFor(string tournamentType) => tournamentType switch
    {
        "Doubles" => "/images/neba-doubles.jpg",
        "Over/Under 50 Doubles" or "Over/Under 40 Doubles" => "/images/neba-overunder.jpg",
        "Trios" => "/images/neba-trios.jpg",
        "Baker" => "/images/neba-team.jpg",
        "Tournament of Champions" or "Invitational" or "Masters" => "/images/neba-major.jpg",
        _ => "/images/neba-singles.jpg",
    };
}