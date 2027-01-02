using Neba.ServiceDefaults.Time;
using Neba.Website.Server.Documents;
using Neba.Website.Server.Tournaments.Schedule;

namespace Neba.Website.Server.Tournaments.Detail;

/// <summary>
/// Full detail view model for a single tournament page.
/// </summary>
public sealed record TournamentDetailViewModel
{
    /// <summary>
    /// Unique tournament identifier.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Publicly displayed tournament name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Human-readable season description, e.g. "2025-2026 Season".
    /// </summary>
    public required string SeasonDescription { get; init; }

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
    /// True while the tournament hasn't been finalized — the only state Truncate/Cancel actions are available from.
    /// </summary>
    public bool IsScheduled => Status == "Scheduled";

    /// <summary>
    /// True when the tournament ran its full planned format to conclusion.
    /// </summary>
    public bool IsCompleted => Status == "Completed";

    /// <summary>
    /// True when the tournament was held but didn't finish as planned.
    /// </summary>
    public bool IsTruncated => Status == "Truncated";

    /// <summary>
    /// True when no official NEBA event took place under this record.
    /// </summary>
    public bool IsCancelled => Status == "Cancelled";

    /// <summary>The Series this tournament is a Stage of, or null.</summary>
    public TournamentSeriesViewModel? Series { get; init; }

    /// <summary>True when the tournament is a Stage of a Series.</summary>
    public bool IsSeriesStage => Series is not null;

    /// <summary>
    /// True for a scheduled tournament whose type has its own rule section. Completed, truncated and
    /// cancelled tournaments get no link, because the rules may have changed since they ran.
    /// </summary>
    public bool ShowRulesLink =>
        IsScheduled && TournamentRulesAnchors.TryGet(TournamentType, out _);

    /// <summary>
    /// Bowlers per entry: 1 for singles-style formats, 2 for doubles, 3 for trios, 5 for baker.
    /// </summary>
    public int TeamSize { get; init; } = 1;

    /// <summary>
    /// Id of last year's tournament of this format; null when there is none.
    /// </summary>
    public string? PreviousTournamentId { get; init; }

    /// <summary>
    /// Teams that defend their title here; empty when there is no previous tournament.
    /// </summary>
    public IReadOnlyList<DefendingTeamViewModel> DefendingChampions { get; init; } = [];

    /// <summary>
    /// Scheduled tournaments only; once the tournament finishes the winners show instead.
    /// </summary>
    public bool ShowDefendingChampions => IsScheduled && DefendingChampions.Count > 0;

    /// <summary>
    /// Same scheduled-only rule as <see cref="ShowRulesLink"/>: a link to check whether a team may enter.
    /// </summary>
    public bool ShowTeamEligibilityLink => IsScheduled && TeamSize > 1;

    /// <summary>
    /// A scheduled Invitational lists the bowlers who qualify to bowl it.
    /// </summary>
    public bool ShowEligibleBowlers => IsScheduled && TournamentType == "Invitational";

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
    /// Amount NEBA itself contributed to the prize fund in USD, independent of sponsors.
    /// </summary>
    public decimal NebaAddedMoney { get; init; }

    /// <summary>
    /// Total entries in the tournament; null when unknown.
    /// </summary>
    public int? EntryCount { get; init; }

    /// <summary>
    /// Pattern length bucket label; null until set.
    /// </summary>
    public string? PatternLengthCategory { get; init; }

    /// <summary>
    /// Pattern ratio category label; null until set.
    /// </summary>
    public string? PatternRatioCategory { get; init; }

    /// <summary>
    /// Date/time at which full oil pattern details become public; null when there's no
    /// restriction, or when the current viewer isn't authenticated (in which case they simply
    /// don't know a reveal date exists — only whether details are currently visible).
    /// </summary>
    public DateTimeOffset? OilPatternRevealDateTime { get; init; }

    /// <summary>
    /// URL to the tournament logo image; null when unavailable.
    /// </summary>
    public Uri? LogoUrl { get; init; }

    /// <summary>
    /// Logo to display: the tournament's own logo when set, otherwise a format-specific default.
    /// </summary>
    public string DisplayLogoSrc => LogoUrl?.AbsoluteUri ?? SeasonTournamentViewModel.DefaultLogoSrcFor(TournamentType);

    /// <summary>
    /// Name of the host bowling center.
    /// </summary>
    public string? BowlingCenterName { get; init; }

    /// <summary>
    /// City of the host bowling center.
    /// </summary>
    public string? BowlingCenterCity { get; init; }

    /// <summary>
    /// State of the host bowling center (two-letter code).
    /// </summary>
    public string? BowlingCenterState { get; init; }

    /// <summary>
    /// Sponsors associated with this tournament.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailSponsorViewModel> Sponsors { get; init; } = [];

    /// <summary>
    /// Oil patterns used in this tournament.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailOilPatternViewModel> OilPatterns { get; init; } = [];

    /// <summary>
    /// Display names of the winning bowler(s); empty for pending or upcoming events.
    /// </summary>
    public IReadOnlyCollection<string> Winners { get; init; } = [];

    /// <summary>
    /// Per-bowler results; empty for upcoming or data-unavailable tournaments.
    /// </summary>
    public IReadOnlyCollection<TournamentResultViewModel> Results { get; init; } = [];

    /// <summary>
    /// True when results are available.
    /// </summary>
    public bool HasResults => Results.Count > 0;

    /// <summary>
    /// The tournament's side prize funds.
    /// </summary>
    public IReadOnlyList<SidePrizeFundViewModel> SidePrizeFunds { get; init; } = [];

    /// <summary>
    /// True when a registration URL is available.
    /// </summary>
    public bool HasRegistrationUrl => RegistrationUrl is not null;

    /// <summary>
    /// Current registration state; null means registration has not opened yet.
    /// </summary>
    public RegistrationStatus? RegistrationStatus => HasRegistrationUrl ? Schedule.RegistrationStatus.Open : null;

    /// <summary>
    /// True when winner(s) have been recorded.
    /// </summary>
    public bool HasWinners => Winners.Count > 0;

    /// <summary>
    /// True when the champion callout (trophy pill/banner) should render. A tournament can have
    /// recorded winners without being title eligible (Truncated, or Completed under the format's
    /// minimum entries) - those results still appear in the Results table below, just not
    /// headlined as a championship.
    /// </summary>
    public bool ShowChampionBadge => HasWinners && TitleEligible;

    /// <summary>
    /// True when a host bowling center is assigned.
    /// </summary>
    public bool HasHost => BowlingCenterName is not null;

    /// <summary>
    /// True when added money is greater than zero.
    /// </summary>
    public bool HasAddedMoney => AddedMoney is > 0;

    /// <summary>
    /// Contributor lines for the added money breakdown: sponsors with a positive amount, largest first
    /// (ties A to Z), then NEBA's own contribution last. A sponsor is one line, with its tournament and
    /// side prize fund money together. Empty when no one is attributed.
    /// </summary>
    public IReadOnlyList<AddedMoneyLineViewModel> AddedMoneyBreakdown
    {
        get
        {
            var lines = ListedSponsors
                .Where(sponsor => sponsor.SponsorshipAmount > 0)
                .OrderByDescending(sponsor => sponsor.SponsorshipAmount)
                .ThenBy(sponsor => sponsor.Name, StringComparer.OrdinalIgnoreCase)
                .Select(sponsor => new AddedMoneyLineViewModel { Name = sponsor.Name, Amount = sponsor.SponsorshipAmount })
                .ToList();

            if (NebaAddedMoney > 0)
            {
                lines.Add(new AddedMoneyLineViewModel { Name = "NEBA", Amount = NebaAddedMoney, IsNeba = true });
            }

            return lines;
        }
    }

    /// <summary>
    /// Sum of all prize money across results.
    /// </summary>
    public decimal TotalPayout => Results.Sum(r => r.PrizeMoney);

    /// <summary>
    /// True when total payout is greater than zero.
    /// </summary>
    public bool HasPayout => TotalPayout > 0;

    /// <summary>
    /// True when at least one sponsor is present.
    /// </summary>
    public bool HasSponsors => Sponsors.Count > 0;

    /// <summary>
    /// The sponsors for the page's sponsor list: the tournament's own sponsors, then any sponsor that only
    /// puts money in a side prize fund. A sponsor is listed once; its amount is its tournament sponsorship
    /// plus what it gives to side prize funds.
    /// </summary>
    public IReadOnlyList<TournamentDetailSponsorViewModel> ListedSponsors
    {
        get
        {
            var fundMoney = SidePrizeFunds
                .SelectMany(f => f.Sources)
                .Where(source => source.SponsorSlug is not null)
                .GroupBy(source => source.SponsorSlug!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => (Source: g.First(), Amount: g.Sum(source => source.Amount)), StringComparer.OrdinalIgnoreCase);

            var listed = Sponsors
                .Select(s => fundMoney.TryGetValue(s.Slug, out var fund)
                    ? s with { SponsorshipAmount = s.SponsorshipAmount + fund.Amount }
                    : s)
                .ToList();

            var slugs = Sponsors.Select(s => s.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);
            listed.AddRange(fundMoney
                .Where(entry => !slugs.Contains(entry.Key))
                .Select(entry => new TournamentDetailSponsorViewModel
                {
                    SponsorId = entry.Key,
                    Name = entry.Value.Source.Name,
                    Slug = entry.Key,
                    LogoUrl = entry.Value.Source.LogoUrl,
                    TitleSponsor = false,
                    SponsorshipAmount = entry.Value.Amount
                }));

            return listed;
        }
    }

    /// <summary>
    /// True when the sponsor list has anyone to show.
    /// </summary>
    public bool HasListedSponsors => ListedSponsors.Count > 0;

    /// <summary>
    /// True when at least one oil pattern is present.
    /// </summary>
    public bool HasOilPatterns => OilPatterns.Count > 0;

    /// <summary>
    /// True when a reveal date/time is known (always false for an anonymous viewer, even if one is set).
    /// </summary>
    public bool HasOilPatternRevealDateTime => OilPatternRevealDateTime is not null;

    /// <summary>
    /// True when the reveal date/time is known and still in the future.
    /// </summary>
    public bool OilPatternRevealIsPending => OilPatternRevealDateTime is { } revealAt && revealAt > DateTimeOffset.UtcNow;

    /// <summary>
    /// True when there's a category chip to show (length or ratio category known) but no full
    /// pattern detail — the shape an anonymous, pre-reveal caller's response takes.
    /// </summary>
    public bool HasReducedOilPatternInfoOnly =>
        !HasOilPatterns && (PatternLengthCategory is not null || PatternRatioCategory is not null);

    /// <summary>
    /// Published articles associated with this tournament; empty when none exist.
    /// </summary>
    public IReadOnlyCollection<TournamentDetailArticleViewModel> Articles { get; init; } = [];

    /// <summary>
    /// True when at least one article is associated with this tournament.
    /// </summary>
    public bool HasArticles => Articles.Count > 0;

    /// <summary>
    /// True when the tournament spans more than one day.
    /// </summary>
    public bool IsMultiDay => EndDate > StartDate;

    // The clock behind "today"; tests set it.
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>
    /// True until the tournament is completed or its end date passes.
    /// </summary>
    public bool IsUpcoming => !IsCompleted && EndDate >= NebaTime.Today(Clock);

    /// <summary>
    /// Results where the bowler competed in the main cut (no side cut).
    /// </summary>
    public IEnumerable<TournamentResultViewModel> MainCutResults =>
        Results.Where(r => r.SideCutName is null);

    /// <summary>
    /// Side cut results grouped into display-ready sections.
    /// </summary>
    public IEnumerable<SideCutGroupViewModel> SideCutGroups =>
        Results
            .Where(r => r.SideCutName is not null)
            .GroupBy(r => r.SideCutName!)
            .Select(g => new SideCutGroupViewModel
            {
                Name = g.Key,
                Indicator = g.First().SideCutIndicator,
                Results = [.. g],
            });

    /// <summary>
    /// Combined bowling center name, city, and state for display; null when host is unknown.
    /// </summary>
    public string? DisplayLocation
    {
        get
        {
            if (BowlingCenterName is null)
            {
                return null;
            }

            if (BowlingCenterCity is null)
            {
                return BowlingCenterName;
            }

            return BowlingCenterState is null
                ? $"{BowlingCenterName} · {BowlingCenterCity}"
                : $"{BowlingCenterName} · {BowlingCenterCity}, {BowlingCenterState}";
        }
    }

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
}