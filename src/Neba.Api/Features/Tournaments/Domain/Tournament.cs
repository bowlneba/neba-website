using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.News.Domain;
using Neba.Api.Features.Seasons.Domain;

using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.ServiceDefaults.Time;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// A NEBA-sanctioned scratch bowling competition consisting of one or more qualifying squads
/// followed by a single-elimination match play championship round to determine a winner.
/// Tournament format, eligibility, and team composition are governed by the associated
/// <see cref="TournamentType"/>.
/// </summary>
public sealed partial class Tournament
    : AggregateRoot
{
    /// <summary>
    /// The number of distinct tournaments in the Invitational's season a bowler must have a result in to be Invitational eligible.
    /// </summary>
    public const int InvitationalEligibilityThreshold = 3;

    /// <summary>
    /// Gets the unique identifier for this tournament.
    /// </summary>
    public required TournamentId Id { get; init; }

    /// <summary>
    /// Gets the publicly displayed name of the tournament as it appears in schedules and results.
    /// </summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the format classification of the tournament, which governs team size, eligibility
    /// restrictions, and match play structure.
    /// See <see cref="TournamentType"/> for valid values.
    /// </summary>
    public TournamentType TournamentType { get; private set; } = TournamentType.Singles;

    /// <summary>
    /// Gets the date on which the first qualifying squad of the tournament is held.
    /// </summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>
    /// Gets the date on which the final round of competition concludes.
    /// For single-day tournaments this will equal <see cref="StartDate"/>.
    /// </summary>
    public DateOnly EndDate { get; private set; }

    /// <summary>
    /// Gets the USBC certification number of the bowling center where the tournament is held,
    /// or <see langword="null"/> if the venue has not yet been assigned.
    /// </summary>
    public CertificationNumber? BowlingCenterId { get; private set; }

    internal BowlingCenter? BowlingCenter { get; init; }

    /// <summary>
    /// Whether this tournament counts toward season statistics and awards calculations.
    /// </summary>
    public bool StatsEligible { get; private set; }

    /// <summary>
    /// Gets the lifecycle status of this tournament.
    /// </summary>
    public TournamentStatus Status { get; private set; } = TournamentStatus.Scheduled;

    /// <summary>
    /// Whether this tournament counts toward a NEBA title. Set once, only when transitioning to
    /// <see cref="TournamentStatus.Completed"/>, from entries compared against
    /// <see cref="TournamentType.MinimumEntries"/> at that moment — never recomputed afterward, so a
    /// later change to <see cref="TournamentType.MinimumEntries"/> can't retroactively affect it.
    /// Always <see langword="false"/> for every other status.
    /// </summary>
    public bool TitleEligible { get; private set; }

    /// <summary>
    /// Gets the oil-to-dry ratio category of the lane condition used in this tournament,
    /// or <see langword="null"/> if the pattern has not yet been designated.
    /// See <see cref="PatternRatioCategory"/> for valid values.
    /// </summary>
    public PatternRatioCategory? PatternRatioCategory { get; private set; }

    /// <summary>
    /// Gets the length category of the oil pattern applied to the lanes for this tournament,
    /// or <see langword="null"/> if the pattern has not yet been designated.
    /// See <see cref="PatternLengthCategory"/> for valid values.
    /// </summary>
    public PatternLengthCategory? PatternLengthCategory { get; private set; }

    /// <summary>
    /// Gets the legacy numeric identifier for this tournament, carried over from the previous
    /// system. <see langword="null"/> for tournaments created after the system migration.
    /// </summary>
    public int? LegacyId { get; internal set; }

    /// <summary>
    /// Gets the unique identifier of the season in which this tournament takes place.
    /// </summary>
    public SeasonId SeasonId { get; private set; }

    internal Season Season { get; init; } = null!;

    /// <summary>
    /// Gets the entry fee amount for this tournament, which is the cost for a team to participate.
    /// </summary>
    public decimal EntryFee { get; private set; }

    /// <summary>
    /// Gets the amount NEBA itself has contributed to the tournament's prize fund, independent of
    /// any sponsor contributions.
    /// </summary>
    public decimal NebaAddedMoney { get; private set; }

    /// <summary>Games each squad bowls; null when unknown.</summary>
    public short? GamesPerSquad { get; private set; }

    /// <summary>One squad cut spot for this many entries; null when the tournament has none recorded.</summary>
    public decimal? SquadCutRatio { get; private set; }

    /// <summary>One finals place for this many entries; null when there is no at-large cut.</summary>
    public decimal? FinalsRatio { get; private set; }

    /// <summary>How the finals are bowled; null when unknown, which is read as a bracket.</summary>
    public FinalsFormat? FinalsFormat { get; private set; }

    /// <summary>
    /// Gets the URL where teams can register for the tournament, or <see langword="null"/> if registration
    /// </summary>
    public Uri? ExternalRegistrationUrl { get; private set; }

    /// <summary>
    /// Optional logo image for promotional display; null if not uploaded.
    /// </summary>
    public StoredFile? Logo { get; private set; }

    /// <summary>
    /// Gets the tournament this one follows in the prior year, if any; its winners are this one's defending champions.
    /// </summary>
    public TournamentId? PreviousTournamentId { get; private set; }

    /// <summary>
    /// When a sync last wrote this tournament's results; null until the first sync. Every sync overwrites it.
    /// </summary>
    public DateTimeOffset? ResultsRecordedAt { get; private set; }

    private readonly List<TournamentSponsor> _sponsors = [];

    /// <summary>
    /// The sponsors associated with this tournament, including title sponsorship designation and
    /// sponsorship amount for each.
    /// </summary>
    public IReadOnlyCollection<TournamentSponsor> Sponsors
        => _sponsors;

    private readonly List<TournamentSideCut> _sideCuts = [];

    /// <summary>The side cuts this tournament has.</summary>
    public IReadOnlyCollection<TournamentSideCut> SideCuts
        => _sideCuts;

    /// <summary>Completed, truncated or cancelled.</summary>
    public bool IsFinished => Status != TournamentStatus.Scheduled;

    /// <summary>Records what the organization management software says. Allowed on a finished tournament.</summary>
    public ErrorOr<Updated> SetSquadSettings(
        short? gamesPerSquad, decimal? squadCutRatio, decimal? finalsRatio, FinalsFormat? finalsFormat)
    {
        if (gamesPerSquad < 1)
        {
            return TournamentErrors.GamesPerSquadOutOfRange;
        }

        if (squadCutRatio is < 1 or > 99.9m)
        {
            return TournamentErrors.SquadCutRatioOutOfRange;
        }

        if (finalsRatio is < 1 or > 99.9m)
        {
            return TournamentErrors.FinalsRatioOutOfRange;
        }

        (GamesPerSquad, SquadCutRatio, FinalsRatio, FinalsFormat) =
            (gamesPerSquad, squadCutRatio, finalsRatio, finalsFormat);
        return Result.Updated;
    }

    /// <summary>Replaces the tournament's side cuts. An empty set removes them all.</summary>
    public ErrorOr<Updated> SetSideCuts(IReadOnlyCollection<TournamentSideCutSetting> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (IsFinished)
        {
            return TournamentErrors.SideCutsLocked;
        }

        if (settings.Count > 0 && TournamentType.TeamSize > 1)
        {
            return TournamentErrors.SideCutsNotAllowedForTeam;
        }

        if (settings.DistinctBy(setting => setting.SideCutId).Count() != settings.Count)
        {
            return TournamentErrors.SideCutRepeated;
        }

        return settings.GroupBy(setting => setting.Priority).Any(pool => pool.DistinctBy(s => s.Ratio).Count() > 1)
            ? TournamentErrors.CombinedSideCutRatiosDiffer
            : ApplySideCuts(settings);
    }

    /// <summary>Gives a tournament with no side cuts the ones its type starts with.</summary>
    public void UseStartingSideCuts(IReadOnlyCollection<SideCut> defined)
    {
        if (!IsFinished && _sideCuts.Count == 0)
        {
            // Starting settings are always in range.
            _ = ApplySideCuts(StartingSideCuts.Resolve(TournamentType, defined));
        }
    }

    /// <summary>Call after <see cref="Update"/> when the type changed.</summary>
    public SideCutTypeChange FollowTypeChange(TournamentType previousType, IReadOnlyCollection<SideCut> defined)
    {
        ArgumentNullException.ThrowIfNull(previousType);

        if (previousType == TournamentType)
        {
            return SideCutTypeChange.Unchanged;
        }

        if (TournamentType.TeamSize > 1)
        {
            if (_sideCuts.Count == 0)
            {
                return SideCutTypeChange.Unchanged;
            }

            _sideCuts.Clear();
            return SideCutTypeChange.Deleted;
        }

        // An unlinked tournament with none gets its set when the Software links it.
        if (IsFinished || (_sideCuts.Count == 0 && LegacyId is null)
            || !HasExactly(StartingSideCuts.Resolve(previousType, defined)))
        {
            return SideCutTypeChange.Unchanged;
        }

        var next = StartingSideCuts.Resolve(TournamentType, defined);
        if (HasExactly(next))
        {
            return SideCutTypeChange.Unchanged;
        }

        _ = ApplySideCuts(next);
        return SideCutTypeChange.Replaced;
    }

    private bool HasExactly(IReadOnlyCollection<TournamentSideCutSetting> settings)
        => _sideCuts.Count == settings.Count
            && _sideCuts.All(s => settings.Contains(new(s.SideCutId, s.Priority, s.Ratio)));

    // Changes rows in place: removing and re-adding one key confuses EF's tracking.
    private ErrorOr<Updated> ApplySideCuts(IReadOnlyCollection<TournamentSideCutSetting> settings)
    {
        var added = new List<TournamentSideCut>();
        foreach (var setting in settings)
        {
            var created = TournamentSideCut.Create(setting.SideCutId, setting.Priority, setting.Ratio);
            if (created.IsError)
            {
                return created.Errors;
            }

            added.Add(created.Value);
        }

        _sideCuts.RemoveAll(existing => added.TrueForAll(s => s.SideCutId != existing.SideCutId));

        foreach (var sideCut in added)
        {
            var existing = _sideCuts.Find(s => s.SideCutId == sideCut.SideCutId);
            if (existing is null)
            {
                _sideCuts.Add(sideCut);
            }
            else
            {
                _ = existing.Change(sideCut.Priority, sideCut.Ratio);
            }
        }

        return Result.Updated;
    }

    /// <summary>
    /// Gets the date/time at which full oil pattern details become visible to callers who lack
    /// the Set Lane Pattern permission, or <see langword="null"/> if there is no reveal
    /// restriction (full details are always visible). Callers holding that permission always see
    /// full details regardless of this value.
    /// </summary>
    public DateTimeOffset? OilPatternRevealDateTime { get; private set; }

    // PostgreSQL stores timestamps to the microsecond. Dropping finer ticks here keeps the in-memory reveal
    // time equal to the stored one, so a job scheduled with it matches the row exactly.
    private const long TicksPerMicrosecond = 10;

    private static DateTimeOffset? TruncateToMicroseconds(DateTimeOffset? value)
        => value is { } instant
            ? new DateTimeOffset(instant.Ticks - (instant.Ticks % TicksPerMicrosecond), instant.Offset)
            : null;

    /// <summary>
    /// When the oil pattern reveal was announced, or <see langword="null"/> if it has not been. Set once.
    /// </summary>
    public DateTimeOffset? OilPatternAnnouncedAtUtc { get; private set; }

    /// <summary>
    /// When the oil pattern reveal should be announced: <paramref name="delay"/> after the reveal time, so the
    /// page shows the pattern before the link is clicked. <see langword="null"/> when there is no reveal time,
    /// it has passed, or the reveal was already announced.
    /// </summary>
    public DateTimeOffset? GetOilPatternAnnouncementTime(DateTimeOffset now, TimeSpan delay)
    {
        return OilPatternRevealDateTime is not { } revealAt
            || revealAt <= now
            || OilPatternAnnouncedAtUtc is not null
            ? null
            : (revealAt + delay);
    }

    /// <summary>
    /// Records that the oil pattern reveal was announced. A second call keeps the first timestamp.
    /// </summary>
    public void MarkOilPatternAnnounced(DateTimeOffset now)
        => OilPatternAnnouncedAtUtc ??= now;

    private readonly List<Squad> _squads = [];

    /// <summary>
    /// The squads scheduled for this tournament.
    /// </summary>
    public IReadOnlyCollection<Squad> Squads
        => _squads.AsReadOnly();

    /// <summary>
    /// Schedules a new squad; returns an error if the date/time falls outside the tournament's
    /// date range or collides with an existing squad's date/time.
    /// </summary>
    public ErrorOr<Success> AddSquad(DateTimeOffset bowlingDateTime, int? maxEntries = null, int? legacyId = null)
    {
        var rangeCheck = ValidateSquadDateInRange(bowlingDateTime);
        if (rangeCheck.IsError)
        {
            return rangeCheck.Errors;
        }

        if (_squads.Any(squad => squad.BowlingDateTimeUtc == bowlingDateTime))
        {
            return TournamentErrors.SquadBowlingDateTimeAlreadyUsed(bowlingDateTime);
        }

        var squad = Squad.Create(bowlingDateTime, maxEntries, legacyId);
        if (squad.IsError)
        {
            return squad.Errors;
        }

        _squads.Add(squad.Value);
        RaiseSquadsChanged();

        return Result.Success;
    }

    /// <summary>
    /// Reschedules or edits a squad; returns an error if the squad doesn't exist, the new
    /// date/time falls outside the tournament's date range, or it collides with another squad.
    /// </summary>
    public ErrorOr<Updated> UpdateSquad(SquadId squadId, DateTimeOffset bowlingDateTime, int? maxEntries)
    {
        var squad = _squads.SingleOrDefault(s => s.Id == squadId);
        if (squad is null)
        {
            return TournamentErrors.SquadNotFound(squadId);
        }

        var rangeCheck = ValidateSquadDateInRange(bowlingDateTime);
        if (rangeCheck.IsError)
        {
            return rangeCheck.Errors;
        }

        if (_squads.Any(s => s.Id != squadId && s.BowlingDateTimeUtc == bowlingDateTime))
        {
            return TournamentErrors.SquadBowlingDateTimeAlreadyUsed(bowlingDateTime);
        }

        var updated = squad.UpdateDetails(bowlingDateTime, maxEntries);
        if (!updated.IsError)
        {
            RaiseSquadsChanged();
        }

        return updated;
    }

    /// <summary>
    /// Removes a squad; returns an error if it doesn't exist.
    /// </summary>
    public ErrorOr<Deleted> RemoveSquad(SquadId squadId)
    {
        var squad = _squads.SingleOrDefault(s => s.Id == squadId);
        if (squad is null)
        {
            return TournamentErrors.SquadNotFound(squadId);
        }

        _squads.Remove(squad);
        RaiseSquadsChanged();

        return Result.Deleted;
    }

    // One pending event per save, so a batch of squad changes makes one job.
    private void RaiseSquadsChanged()
    {
        if (!DomainEvents.OfType<TournamentSquadsChanged>().Any())
        {
            AddDomainEvent(new TournamentSquadsChanged { TournamentId = Id });
        }
    }

    private ErrorOr<Success> ValidateSquadDateInRange(DateTimeOffset bowlingDateTime)
    {
        // A squad's date is the date at the center, in Eastern time: an 8 PM squad is already tomorrow in UTC.
        var bowlingDate = NebaTime.DateOf(bowlingDateTime);

        return bowlingDate < StartDate || bowlingDate > EndDate
            ? TournamentErrors.SquadDateOutOfRange(bowlingDateTime, StartDate, EndDate)
            : Result.Success;
    }

    /// <summary>
    /// Creates a new tournament, validating name, dates, and entry fee.
    /// </summary>
    public static ErrorOr<Tournament> Create(
        string name,
        TournamentType tournamentType,
        DateOnly startDate,
        DateOnly endDate,
        SeasonId seasonId,
        bool statsEligible,
        decimal entryFee,
        CertificationNumber? bowlingCenterId = null,
        Uri? externalRegistrationUrl = null,
        StoredFile? logo = null,
        PatternLengthCategory? patternLengthCategory = null,
        PatternRatioCategory? patternRatioCategory = null,
        DateTimeOffset? oilPatternRevealDateTime = null,
        decimal nebaAddedMoney = 0,
        PreviousTournamentFacts? previousTournament = null,
        TournamentId? id = null,
        int? legacyId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return TournamentErrors.NameRequired;
        }

        if (startDate > endDate)
        {
            return TournamentErrors.EndDateBeforeStartDate(startDate, endDate);
        }

        if (entryFee < 0)
        {
            return TournamentErrors.InvalidEntryFee(entryFee);
        }

        if (nebaAddedMoney < 0)
        {
            return TournamentErrors.InvalidNebaAddedMoney(nebaAddedMoney);
        }

        var previousError = ValidatePreviousTournament(null, tournamentType, startDate, previousTournament);
        if (previousError is { } error)
        {
            return error;
        }

        var tournament = new Tournament
        {
            Id = id ?? TournamentId.New(),
            Name = name,
            TournamentType = tournamentType,
            StartDate = startDate,
            EndDate = endDate,
            SeasonId = seasonId,
            StatsEligible = statsEligible,
            EntryFee = entryFee,
            NebaAddedMoney = nebaAddedMoney,
            BowlingCenterId = bowlingCenterId,
            ExternalRegistrationUrl = externalRegistrationUrl,
            Logo = logo,
            PatternLengthCategory = patternLengthCategory,
            PatternRatioCategory = patternRatioCategory,
            OilPatternRevealDateTime = TruncateToMicroseconds(oilPatternRevealDateTime),
            PreviousTournamentId = previousTournament?.Id,
            LegacyId = legacyId
        };

        return tournament;
    }

    /// <summary>
    /// Replaces this tournament's editable fields, re-validating the same invariants <see cref="Create"/> enforces.
    /// </summary>
    public ErrorOr<Updated> Update(
        string name,
        TournamentType tournamentType,
        DateOnly startDate,
        DateOnly endDate,
        SeasonId seasonId,
        bool statsEligible,
        decimal entryFee,
        decimal nebaAddedMoney,
        CertificationNumber? bowlingCenterId,
        Uri? externalRegistrationUrl,
        StoredFile? logo,
        PatternLengthCategory? patternLengthCategory,
        PatternRatioCategory? patternRatioCategory,
        PreviousTournamentFacts? previousTournament)
    {
        if (IsFinished && tournamentType != TournamentType)
        {
            return TournamentErrors.TournamentTypeLocked;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return TournamentErrors.NameRequired;
        }

        if (startDate > endDate)
        {
            return TournamentErrors.EndDateBeforeStartDate(startDate, endDate);
        }

        if (entryFee < 0)
        {
            return TournamentErrors.InvalidEntryFee(entryFee);
        }

        if (nebaAddedMoney < 0)
        {
            return TournamentErrors.InvalidNebaAddedMoney(nebaAddedMoney);
        }

        var previousError = ValidatePreviousTournament(Id, tournamentType, startDate, previousTournament);
        if (previousError is { } error)
        {
            return error;
        }

        // Season and stats eligibility decide whether the tournament may still date a Series' point list.
        if (startDate != StartDate || endDate != EndDate || tournamentType != TournamentType
            || seasonId != SeasonId || statsEligible != StatsEligible)
        {
            RaiseChanged();
        }

        Name = name;
        TournamentType = tournamentType;
        StartDate = startDate;
        EndDate = endDate;
        SeasonId = seasonId;
        StatsEligible = statsEligible;
        EntryFee = entryFee;
        NebaAddedMoney = nebaAddedMoney;
        BowlingCenterId = bowlingCenterId;
        ExternalRegistrationUrl = externalRegistrationUrl;
        Logo = logo;

        // With a pattern set, every page shows the pattern's categories, and the saved ones are the season's plan.
        // Keep the plan.
        if (_oilPatterns.Count != 1)
        {
            PatternLengthCategory = patternLengthCategory;
            PatternRatioCategory = patternRatioCategory;
        }

        PreviousTournamentId = previousTournament?.Id;

        return Result.Updated;
    }

    // A Non-Champions tournament has no defending champions. Otherwise the previous tournament must be a different
    // tournament of the same type that ends before this one starts.
    private static Error? ValidatePreviousTournament(
        TournamentId? selfId,
        TournamentType tournamentType,
        DateOnly startDate,
        PreviousTournamentFacts? previous)
    {
        if (previous is not { } facts)
        {
            return null;
        }

        if (tournamentType == TournamentType.NonChampions)
        {
            return TournamentErrors.PreviousTournamentNotAllowed(tournamentType);
        }

        if (selfId is { } id && facts.Id == id)
        {
            return TournamentErrors.PreviousTournamentIsSelf;
        }

        if (facts.TournamentType != tournamentType)
        {
            return TournamentErrors.PreviousTournamentTypeMismatch(facts.TournamentType, tournamentType);
        }

        return facts.EndDate >= startDate
            ? TournamentErrors.PreviousTournamentNotBefore(facts.EndDate, startDate)
            : null;
    }

    /// <summary>
    /// Replaces the tournament's logo, or clears it when <paramref name="logo"/> is <see langword="null"/>.
    /// </summary>
    public void ChangeLogo(StoredFile? logo)
        => Logo = logo;

    /// <summary>
    /// Adds a sponsor; returns an error if already added or a title sponsor conflict exists.
    /// </summary>
    public ErrorOr<Success> AddSponsor(SponsorId sponsorId, bool titleSponsor, decimal sponsorshipAmount)
    {
        if (_sponsors.Any(tournamentSponsor => tournamentSponsor.SponsorId == sponsorId))
        {
            return TournamentErrors.SponsorAlreadyAdded(sponsorId);
        }

        if (titleSponsor && _sponsors.Any(tournamentSponsor => tournamentSponsor.TitleSponsor))
        {
            return TournamentErrors.TitleSponsorAlreadyAdded(_sponsors.Single(tournamentSponsor => tournamentSponsor.TitleSponsor).SponsorId);
        }

        var sponsor = TournamentSponsor.Create(sponsorId, titleSponsor, sponsorshipAmount);
        if (sponsor.IsError)
        {
            return sponsor.Errors;
        }

        _sponsors.Add(sponsor.Value);

        return Result.Success;
    }

    /// <summary>
    /// Changes an attached sponsor's amount; returns an error if the sponsor isn't attached or the amount is negative.
    /// </summary>
    public ErrorOr<Success> ChangeSponsorAmount(SponsorId sponsorId, decimal sponsorshipAmount)
    {
        var sponsor = _sponsors.SingleOrDefault(tournamentSponsor => tournamentSponsor.SponsorId == sponsorId);

        return sponsor is null
            ? TournamentErrors.SponsorNotAttached(sponsorId)
            : sponsor.ChangeSponsorshipAmount(sponsorshipAmount);
    }

    /// <summary>
    /// Removes a sponsor; returns an error if the sponsor isn't currently attached.
    /// </summary>
    public ErrorOr<Deleted> RemoveSponsor(SponsorId sponsorId)
    {
        var sponsor = _sponsors.SingleOrDefault(tournamentSponsor => tournamentSponsor.SponsorId == sponsorId);

        if (sponsor is null)
        {
            return TournamentErrors.SponsorNotAttached(sponsorId);
        }

        _sponsors.Remove(sponsor);

        return Result.Deleted;
    }

    private readonly List<Article> _articles = [];

    internal IReadOnlyCollection<Article> Articles
        => _articles.AsReadOnly();

    private readonly List<TournamentOilPattern> _oilPatterns = [];

    /// <summary>
    /// Oil patterns used in this tournament and the rounds each was applied to.
    /// </summary>
    public IReadOnlyCollection<TournamentOilPattern> OilPatterns
        => _oilPatterns;

    /// <summary>
    /// Associates an oil pattern for the given rounds; appends rounds if pattern already exists.
    /// </summary>
    public ErrorOr<Success> AddOilPattern(OilPatternId oilPatternId, params TournamentRound[] tournamentRounds)
    {
        ArgumentNullException.ThrowIfNull(tournamentRounds);

        var existingOilPattern = _oilPatterns.SingleOrDefault(top => top.OilPatternId == oilPatternId);
        if (existingOilPattern is not null)
        {
            foreach (var round in tournamentRounds)
            {
                var result = existingOilPattern.AddTournamentRound(round);

                if (result.IsError)
                {
                    return result.Errors;
                }
            }

            return Result.Success;
        }

        var newOilPatternResult = TournamentOilPattern.Create(oilPatternId, tournamentRounds);

        if (newOilPatternResult.IsError)
        {
            return newOilPatternResult.Errors;
        }

        _oilPatterns.Add(newOilPatternResult.Value);

        return Result.Success;
    }

    /// <summary>
    /// Leaves <paramref name="oilPatternId"/> as the tournament's only oil pattern, used for qualifying and match play,
    /// and sets its reveal time.
    /// </summary>
    public ErrorOr<Updated> SetOilPattern(OilPatternId oilPatternId, DateTimeOffset? revealDateTime)
    {
        _oilPatterns.RemoveAll(pattern => pattern.OilPatternId != oilPatternId);

        // A pattern kept from a tournament that had two covers only its own rounds.
        TournamentRound[] missing = [.. new[] { TournamentRound.Qualifying, TournamentRound.MatchPlay }
            .Except(_oilPatterns.SelectMany(pattern => pattern.TournamentRounds))];

        if (missing.Length > 0)
        {
            var added = AddOilPattern(oilPatternId, missing);

            if (added.IsError)
            {
                return added.Errors;
            }
        }

        OilPatternRevealDateTime = TruncateToMicroseconds(revealDateTime?.ToUniversalTime());

        return Result.Updated;
    }

    /// <summary>
    /// Removes the oil pattern and its reveal time. Does nothing when there is neither.
    /// </summary>
    public void RemoveOilPattern()
    {
        _oilPatterns.Clear();
        OilPatternRevealDateTime = null;
    }

    /// <summary>
    /// Marks the tournament complete, allowing results to be recorded. Returns an error if the
    /// tournament has already been finalized (completed, truncated, or cancelled). Carries no
    /// other business-rule gate today — the caller (currently the legacy backdoor sync; later a
    /// UI-driven endpoint) is responsible for deciding a tournament is actually done.
    /// Aggregate-level invariants for what "may be completed" are deferred until that UI-driven
    /// endpoint replaces the legacy backdoor as the caller.
    /// </summary>
    /// <param name="entryCount">
    /// Supplied by the caller (the legacy completion sync today) and compared against
    /// <see cref="TournamentType.MinimumEntries"/> to freeze <see cref="TitleEligible"/> — the
    /// aggregate enforces the rule, the caller supplies the fact, per the cross-aggregate-data
    /// pattern.
    /// </param>
    public ErrorOr<Success> CompleteTournament(int entryCount)
    {
        if (Status != TournamentStatus.Scheduled)
        {
            return TournamentErrors.TournamentAlreadyFinalized;
        }

        Status = TournamentStatus.Completed;
        TitleEligible = entryCount >= TournamentType.MinimumEntries;

        return Result.Success;
    }

    /// <summary>
    /// Marks the tournament truncated — held, but didn't finish as planned. A board-level decision,
    /// made from the website admin panel; never title-eligible.
    /// </summary>
    public ErrorOr<Success> TruncateTournament()
    {
        if (Status != TournamentStatus.Scheduled)
        {
            return TournamentErrors.TournamentAlreadyFinalized;
        }

        Status = TournamentStatus.Truncated;

        return Result.Success;
    }

    /// <summary>
    /// Marks the tournament cancelled — no official NEBA event took place under this record. A
    /// board-level decision, made from the website admin panel.
    /// </summary>
    public ErrorOr<Success> CancelTournament()
    {
        if (Status != TournamentStatus.Scheduled)
        {
            return TournamentErrors.TournamentAlreadyFinalized;
        }

        Status = TournamentStatus.Cancelled;

        // A cancelled tournament never followed its previous tournament, so it frees the link for a replacement.
        PreviousTournamentId = null;

        RaiseChanged();

        return Result.Success;
    }

    // One pending event per save, so an edit that changes several fields makes one job.
    private void RaiseChanged()
    {
        if (!DomainEvents.OfType<TournamentChanged>().Any())
        {
            AddDomainEvent(new TournamentChanged { TournamentId = Id });
        }
    }

    private readonly List<TournamentResult> _results = [];

    /// <summary>
    /// Results recorded for this tournament, one per bowler; empty until the tournament is
    /// complete and results have been recorded.
    /// </summary>
    public IReadOnlyCollection<TournamentResult> Results
        => _results;

    private readonly List<SkippedTournamentResult> _skippedResults = [];

    /// <summary>Software result rows the last sync could not record, one per legacy bowler. Replaced by every sync.</summary>
    public IReadOnlyCollection<SkippedTournamentResult> SkippedResults
        => _skippedResults;

    /// <summary>
    /// Replaces the skipped rows with what this sync skipped, in place by legacy bowler id, and removes the stored result
    /// of each skipped bowler that maps to a website bowler, so earnings never count money the Software no longer backs.
    /// Nothing changes unless every row is valid.
    /// </summary>
    public ErrorOr<Success> ReplaceSkippedResults(IReadOnlyCollection<SkippedResultDefinition> skipped)
    {
        ArgumentNullException.ThrowIfNull(skipped);

        if (Status == TournamentStatus.Scheduled || Status == TournamentStatus.Cancelled)
        {
            return TournamentErrors.TournamentNotFinalized;
        }

        var duplicate = skipped.GroupBy(row => row.LegacyBowlerId).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            return TournamentErrors.SkippedResultDuplicated(duplicate.Key);
        }

        var candidates = skipped
            .Select(row => (Definition: row, Created: SkippedTournamentResult.Create(
                row.LegacyBowlerId, row.Reason, row.RowCount, row.SoftwarePrizeMoney, row.ErrorCode)))
            .ToList();

        var errors = candidates.Where(c => c.Created.IsError).SelectMany(c => c.Created.Errors).ToList();
        if (errors.Count > 0)
        {
            return errors;
        }

        _skippedResults.RemoveAll(existing => !skipped.Any(row => row.LegacyBowlerId == existing.LegacyBowlerId));

        foreach (var (definition, created) in candidates)
        {
            var existing = _skippedResults.Find(row => row.LegacyBowlerId == definition.LegacyBowlerId);
            if (existing is null)
            {
                _skippedResults.Add(created.Value);
                continue;
            }

            var updated = existing.Update(definition.Reason, definition.RowCount, definition.SoftwarePrizeMoney, definition.ErrorCode);
            if (updated.IsError)
            {
                return updated.Errors; // Create passed the same rules, so this does not happen.
            }
        }

        foreach (var row in skipped.Where(row => row.BowlerId is not null))
        {
            var removed = _results.Find(result => result.BowlerId == row.BowlerId);
            if (removed is null)
            {
                continue;
            }

            _skippedResults.Find(entry => entry.LegacyBowlerId == row.LegacyBowlerId)!
                .KeepScholarship(removed.IsScholarship);
            _results.Remove(removed);
        }

        return Result.Success;
    }

    /// <summary>
    /// Records a bowler's result; returns an error if the tournament isn't finalized (Completed or
    /// Truncated) or the bowler already has a result recorded.
    /// </summary>
    /// <remarks>
    /// Results are only ever added after the tournament is finalized, never before — this mirrors
    /// nebamgmt-v3's own flow, where finalists' results are entered manually while the tournament is
    /// still open, then the Software auto-generates participation placeholders for everyone else at
    /// the moment it's marked complete (see `docs/plans/software-backdoor-complete-tournament.md`).
    /// The website only sees results once, in one batch, via <c>SyncTournamentResultsJob</c>, which
    /// is chained from <c>CompleteTournamentSyncJob</c> and therefore always runs after
    /// <see cref="CompleteTournament"/>/<see cref="TruncateTournament"/> has already set
    /// <see cref="Status"/> — this guard exists to enforce that ordering on the website side too, not
    /// to support results trickling in before finalization the way the Software's manual entry does.
    /// </remarks>
    public ErrorOr<Success> AddResult(
        BowlerId bowlerId, int place, decimal prizeMoney, int points, DateOnly? dateOfBirth = null, int? legacyBowlerId = null)
    {
        if (Status == TournamentStatus.Scheduled || Status == TournamentStatus.Cancelled)
        {
            return TournamentErrors.TournamentNotFinalized;
        }

        if (_results.Any(result => result.BowlerId == bowlerId))
        {
            return TournamentErrors.ResultAlreadyRecorded(bowlerId);
        }

        var result = TournamentResult.Create(bowlerId, place, prizeMoney, points);
        if (result.IsError)
        {
            return result.Errors;
        }

        result.Value.StartAsScholarshipIfMinor(dateOfBirth, EndDate);

        // A result an earlier sync skipped comes back with the mark it had.
        var kept = _skippedResults.Find(row => row.LegacyBowlerId == legacyBowlerId)?.RemovedScholarship;
        if (kept is { } mark)
        {
            result.Value.RestoreScholarship(mark);
        }

        _results.Add(result.Value);

        return Result.Success;
    }

    /// <summary>
    /// Records a bowler's result, or updates it in place when the bowler already has one. Used by the legacy
    /// sync, where a corrected place, prize or points value in the Software must overwrite the stored result.
    /// </summary>
    public ErrorOr<Success> UpsertResult(
        BowlerId bowlerId, int place, decimal prizeMoney, int points, DateOnly? dateOfBirth = null, int? legacyBowlerId = null)
    {
        var existing = _results.FirstOrDefault(result => result.BowlerId == bowlerId);

        if (existing is null)
        {
            return AddResult(bowlerId, place, prizeMoney, points, dateOfBirth, legacyBowlerId);
        }

        return Status == TournamentStatus.Scheduled || Status == TournamentStatus.Cancelled
            ? TournamentErrors.TournamentNotFinalized
            : existing.Update(place, prizeMoney, points);
    }

    /// <summary>
    /// Marks or clears a result's prize money as scholarship (SMART). The tax year is the year the tournament ends.
    /// </summary>
    public ErrorOr<Success> SetResultScholarship(BowlerId bowlerId, bool isScholarship, DateOnly? dateOfBirth)
    {
        var result = _results.FirstOrDefault(entry => entry.BowlerId == bowlerId);

        return result is null
            ? TournamentResultErrors.NotFound
            : result.SetScholarship(isScholarship, dateOfBirth, EndDate.Year);
    }

    /// <summary>
    /// Signals that a sync finished writing this tournament's results and stamps <see cref="ResultsRecordedAt"/>. Call it
    /// after the <see cref="UpsertResult"/> loop on every sync, including one that adds nothing, so a re-sync redelivers the
    /// event. Calls before one save raise one event. Complete and Truncate raise nothing: in the legacy chain the results
    /// arrive after the status flips.
    /// </summary>
    public ErrorOr<Success> MarkResultsRecorded(DateTimeOffset now)
    {
        if (Status == TournamentStatus.Scheduled || Status == TournamentStatus.Cancelled)
        {
            return TournamentErrors.TournamentNotFinalized;
        }

        // Every sync overwrites it, so it says when the Software's results last reached the website.
        // Cut to microseconds (Tournament's existing helper) so the in-memory value equals the stored one.
        ResultsRecordedAt = TruncateToMicroseconds(now);

        // One pending event per save, so a second call before the save makes no second job.
        if (!DomainEvents.OfType<TournamentResultsRecorded>().Any())
        {
            AddDomainEvent(new TournamentResultsRecorded { TournamentId = Id });
        }

        return Result.Success;
    }
}