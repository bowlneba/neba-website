using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series.Domain;

public sealed partial class Series
{
    /// <summary>The tournament whose end date the point list uses. Null means the last Qualifying tournament.</summary>
    public TournamentId? PointsListTournamentId { get; private set; }

    /// <summary>The point list's state. It sits between the Qualifying Stages and the Survivor Stages.</summary>
    public StageStatus PointsListStatus { get; private set; } = StageStatus.Pending;

    /// <summary>When the point list was computed. Null while pending.</summary>
    public DateTimeOffset? PointsListComputedAt { get; private set; }

    /// <summary>When the point list became Official. Null unless Official.</summary>
    public DateTimeOffset? PointsListOfficialAt { get; private set; }

    /// <summary>True when the point list's inputs may have changed since it was computed.</summary>
    public bool PointsListIsStale { get; private set; }

    private readonly List<PointsListOverride> _pointsListOverrides = [];

    /// <summary>The staff picks on the point list.</summary>
    public IReadOnlyCollection<PointsListOverride> PointsListOverrides
        => _pointsListOverrides.AsReadOnly();

    /// <summary>False once the first Survivor Stage (with none, the Placement Stage) is Official.</summary>
    public bool CanChangePointsListTournament
        => !SeriesAdvancementRules.PointsTournamentClosed(_stages.Select(s => (s.Order, s.Kind, s.Status)));

    /// <summary>
    /// Sets the tournament that dates the point list; null means the last Qualifying tournament. Returns true when it
    /// changed, in which case the caller then calls <see cref="RecalculatePointsList"/> with facts read for the new value.
    /// While the Series is unlocked the choice is checked again even when unchanged, because the Stages may have moved.
    /// </summary>
    public ErrorOr<bool> SetPointsListTournament(
        TournamentId? tournamentId,
        IReadOnlyDictionary<TournamentId, StageTournamentFacts> tournaments,
        OfficialReset reset)
    {
        ArgumentNullException.ThrowIfNull(tournaments);

        var changed = tournamentId != PointsListTournamentId;
        if (!changed && (IsLocked || tournamentId is null))
        {
            return false;
        }

        if (changed && !CanChangePointsListTournament)
        {
            return SeriesAdvancementErrors.PointsTournamentClosed;
        }

        if (tournamentId is { } id && CheckPointsTournament(id, tournaments) is { } problem)
        {
            return problem;
        }

        if (changed && PointsListStatus == StageStatus.Official && reset == OfficialReset.Refuse)
        {
            return SeriesAdvancementErrors.PointsListConfirmationRequired;
        }

        PointsListTournamentId = tournamentId;

        return changed;
    }

    /// <summary>
    /// Starts the point list again after its tournament changed. It ends Computed, to be marked Official again, or Pending
    /// when the new tournament is not ready. Computed later Stages follow; one that cannot be recalculated is marked Stale.
    /// </summary>
    public AdvanceResult RecalculatePointsList(AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var trace = new FoldTrace { Changed = true, StatusChanged = PointsListStatus != StageStatus.Pending };

        PointsListStatus = StageStatus.Pending;
        PointsListComputedAt = null;
        PointsListOfficialAt = null;
        PointsListIsStale = false;

        FoldFromPointsList(FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    private Error? CheckPointsTournament(
        TournamentId tournamentId, IReadOnlyDictionary<TournamentId, StageTournamentFacts> tournaments)
    {
        if (LastQualifyingStage is not { } last)
        {
            return SeriesAdvancementErrors.PointsTournamentNeedsQualifying;
        }

        if (!tournaments.TryGetValue(tournamentId, out var chosen) || !tournaments.TryGetValue(last.TournamentId, out var lastFacts))
        {
            return SeriesAdvancementErrors.PointsTournamentNotFound;
        }

        var finalsStart = FirstFinalsStage is { } finals && tournaments.TryGetValue(finals.TournamentId, out var finalsFacts)
            ? finalsFacts.StartDate
            : (DateOnly?)null;

        return SeriesAdvancementRules.PointsTournamentProblem(
            SeasonId, chosen, last.TournamentId, lastFacts.EndDate, finalsStart);
    }

    // The first Survivor Stage, else the Placement Stage.
    private SeriesStage? FirstFinalsStage
        => Ordered().FirstOrDefault(stage => stage.Kind != StageKind.Qualifying);

    /// <summary>Why the point list cannot be made Official, or null when it can.</summary>
    public Error? MakePointsListOfficialBlocker()
    {
        return SeriesAdvancementRules.MakePointsListOfficialBlocker(
            PointsListStatus,
            PointsListIsStale,
            SeriesAdvancementRules.FirstUnofficialEarlierOrder(
                _stages.Select(s => (s.Order, s.Status)), (LastQualifyingStage?.Order ?? 0) + 1));
    }

    /// <summary>Marks the point list Official. A list that is already Official is left alone.</summary>
    public ErrorOr<AdvanceResult> MakePointsListOfficial(int expectedVersion, DateTimeOffset now)
    {
        if (PointsListStatus == StageStatus.Official)
        {
            return AdvanceResult.None; // before the version check, so a retry never conflicts
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (MakePointsListOfficialBlocker() is { } blocker)
        {
            return blocker;
        }

        SetPointsListOfficial(now);

        return Finish(new FoldTrace { Changed = true, StatusChanged = true });
    }

    /// <summary>Forced fold from the point list to the end, with the same confirmation rule as a Stage Recompute.</summary>
    public ErrorOr<AdvanceResult> RecomputePointsList(
        OfficialReset reset, int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (LastQualifyingStage is not { } last)
        {
            return SeriesAdvancementErrors.NoPointsList;
        }

        var confirmation = ConfirmationNeeded(last.Order + 1, PointsListStatus, reset);
        if (confirmation is { } error)
        {
            return error;
        }

        var trace = new FoldTrace();
        FoldFromPointsList(FoldMode.ResetOfficial, facts, now, trace);

        return Finish(trace);
    }

    /// <summary>Adds a bowler who is not in the field to the point list, then recomputes inline.</summary>
    public ErrorOr<AdvanceResult> AddToPointsList(
        BowlerId bowlerId, int points, string reason, string createdBy,
        int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var target = PointsListOverrideTarget(expectedVersion);

        return (
            target.IsError,
            _fieldEntries.Exists(e => e.BowlerId == bowlerId),
            _pointsListOverrides.Exists(o => o.BowlerId == bowlerId)) switch
        {
            (true, _, _) => target.Errors,
            (_, true, _) => SeriesAdvancementErrors.BowlerAlreadyInField,
            (_, _, true) => SeriesAdvancementErrors.PointsListOverrideExists,
            _ => ApplyPointsListOverride(OverrideKind.Add, bowlerId, points, reason, createdBy, facts, now),
        };
    }

    /// <summary>Removes a bowler the calculation put on the point list and bars them from it, then recomputes inline.</summary>
    public ErrorOr<AdvanceResult> ClearFromPointsList(
        BowlerId bowlerId, string reason, string createdBy,
        int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var target = PointsListOverrideTarget(expectedVersion);

        return (
            target.IsError,
            _pointsListOverrides.Exists(o => o.BowlerId == bowlerId),
            _fieldEntries.Exists(e => e.IsBackfill && e.BowlerId == bowlerId)) switch
        {
            (true, _, _) => target.Errors,
            (_, true, _) => SeriesAdvancementErrors.PointsListOverrideExists,
            (_, _, false) => SeriesAdvancementErrors.BowlerNotOnPointsList,
            _ => ApplyPointsListOverride(OverrideKind.Clear, bowlerId, null, reason, createdBy, facts, now),
        };
    }

    /// <summary>Removes a pick and recomputes inline. A missing pick returns success, so a retry never conflicts.</summary>
    public ErrorOr<AdvanceResult> RemovePointsListOverride(
        PointsListOverrideId overrideId, int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var existing = _pointsListOverrides.Find(o => o.Id == overrideId);
        if (existing is null)
        {
            return AdvanceResult.None;
        }

        var target = PointsListOverrideTarget(expectedVersion);
        if (target.IsError)
        {
            return target.Errors;
        }

        _pointsListOverrides.Remove(existing);

        if (ComputePointsList(facts) is null)
        {
            _pointsListOverrides.Add(existing);
            return SeriesAdvancementErrors.PointsListCannotRebuild;
        }

        var trace = new FoldTrace { Changed = true };
        FoldFromPointsList(FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    private ErrorOr<Success> PointsListOverrideTarget(int expectedVersion)
    {
        var version = EnsureVersion(expectedVersion);

        return (version.IsError, PointsListStatus == StageStatus.Computed) switch
        {
            (true, _) => version.Errors,
            (_, false) => SeriesAdvancementErrors.PointsListNotEditable(PointsListStatus),
            _ => Result.Success,
        };
    }

    private ErrorOr<AdvanceResult> ApplyPointsListOverride(
        OverrideKind kind, BowlerId bowlerId, int? points, string reason, string createdBy,
        AdvancementFacts facts, DateTimeOffset now)
    {
        var created = PointsListOverride.Create(kind, bowlerId, points, reason, createdBy, now);
        if (created.IsError)
        {
            return created.Errors;
        }

        _pointsListOverrides.Add(created.Value);

        // Checked with the pick in place: an add that fills the last vacancy needs no points.
        if (ComputePointsList(facts) is null)
        {
            _pointsListOverrides.Remove(created.Value);
            return SeriesAdvancementErrors.PointsListCannotRebuild;
        }

        var trace = new FoldTrace { Changed = true, PointsListOverrideId = created.Value.Id };
        FoldFromPointsList(FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    private void FoldFromPointsList(FoldMode mode, AdvancementFacts facts, DateTimeOffset now, FoldTrace trace)
    {
        if (LastQualifyingStage is { } last)
        {
            EvaluatePointsList(mode, facts, now, trace);
            Fold(last.Order + 1, mode, facts, now, trace);
        }
    }

    // The walk goes on past a Pending list: a later Stage that was already computed must then be marked Stale, and a
    // Pending one stops the walk itself.
    private void EvaluatePointsList(FoldMode mode, AdvancementFacts facts, DateTimeOffset now, FoldTrace trace)
    {
        var computation = ComputePointsList(facts);

        if (computation is null)
        {
            EvaluateUncomputablePointsList(mode, now, trace);
            return;
        }

        if (PointsListStatus == StageStatus.Official && mode == FoldMode.KeepOfficial)
        {
            if (!SameAsStored(computation))
            {
                MarkPointsListStale(trace);
            }

            return;
        }

        if (PointsListStatus == StageStatus.Pending || !SameAsStored(computation)
            || (mode == FoldMode.ResetOfficial && PointsListStatus == StageStatus.Official))
        {
            ReplacePointsList(computation, now, trace);
        }
        else if (PointsListIsStale)
        {
            PointsListIsStale = false;
            trace.Changed = true;
        }
    }

    // A list that cannot be calculated. A Pending list holds nobody; otherwise its entries stay, minus anyone who now qualifies.
    private void EvaluateUncomputablePointsList(FoldMode mode, DateTimeOffset now, FoldTrace trace)
    {
        if (PointsListStatus == StageStatus.Pending)
        {
            // A list that was reset and cannot be calculated holds nobody.
            if (_fieldEntries.RemoveAll(e => e.IsBackfill) > 0)
            {
                trace.Changed = true;
            }

            BackfillAsOf = null;

            return;
        }

        // The list cannot be rebuilt: its entries stay, minus anyone who now qualifies outright.
        var qualified = BowlersQualifiedBefore(int.MaxValue);
        if (_fieldEntries.RemoveAll(e => e.IsBackfill && qualified.Contains(e.BowlerId)) > 0)
        {
            trace.Changed = true;
        }

        if (mode == FoldMode.ResetOfficial && PointsListStatus == StageStatus.Official)
        {
            SetPointsListComputed(now);
            trace.Changed = true;
            trace.StatusChanged = true;
        }

        MarkPointsListStale(trace);
    }

    private bool SameAsStored(PointsListComputation computation)
        => BackfillAsOf == computation.AsOf
            && SameSet(StoredDrafts(null), computation.Entries, d => d.BowlerId)
            && _pointsListOverrides.OrderBy(o => o.Id).Select(o => new PointsListOverrideEffect(o.Id, o.Applied))
                .SequenceEqual(computation.Effects.OrderBy(e => e.OverrideId));

    private void ReplacePointsList(PointsListComputation computation, DateTimeOffset now, FoldTrace trace)
    {
        var statusBefore = PointsListStatus;

        BackfillAsOf = computation.AsOf;
        SyncEntries(null, computation.Entries);

        foreach (var effect in computation.Effects)
        {
            _pointsListOverrides.Single(o => o.Id == effect.OverrideId).Applied = effect.Applied;
        }

        SetPointsListComputed(now);
        trace.Changed = true;
        trace.StatusChanged |= statusBefore != StageStatus.Computed;
    }

    private sealed record PointsListComputation(
        DateOnly AsOf, IReadOnlyList<FieldEntryDraft> Entries, IReadOnlyList<PointsListOverrideEffect> Effects);

    // Null when the list cannot be calculated: a Qualifying Stage is pending, the chosen tournament is no longer valid, or
    // the points are not ready.
    private PointsListComputation? ComputePointsList(AdvancementFacts facts)
    {
        var qualifying = Ordered().Where(s => s.Kind == StageKind.Qualifying).ToList();

        if (qualifying.Count == 0 || qualifying.Exists(s => s.Status == StageStatus.Pending)
            || !facts.Tournaments.TryGetValue(qualifying[^1].TournamentId, out var lastTournament))
        {
            return null;
        }

        if (facts.Backfill?.ChosenTournament is { } chosen
            && SeriesAdvancementRules.PointsTournamentProblem(
                SeasonId, chosen, qualifying[^1].TournamentId, lastTournament.EndDate, FinalsStart(facts)) is not null)
        {
            return null;
        }

        var asOf = facts.Backfill?.AsOf ?? lastTournament.EndDate;
        var inField = BowlersQualifiedBefore(int.MaxValue);

        var adds = _pointsListOverrides.Where(o => o.Kind == OverrideKind.Add && !inField.Contains(o.BowlerId)).ToList();
        var effects = _pointsListOverrides.ConvertAll(o => new PointsListOverrideEffect(o.Id, !inField.Contains(o.BowlerId)));
        var entries = adds.ConvertAll(o => new FieldEntryDraft(o.BowlerId, null, null, o.Points, true));

        var open = qualifying.Sum(VacanciesOf) - adds.Count;
        var historical = facts.Backfill is { IsHistorical: true };

        // A pre-2026 list is picked by hand, so the website adds nobody to it.
        if (open <= 0 || historical)
        {
            return new PointsListComputation(asOf, entries, effects);
        }

        if (facts.Backfill is not { Ready: true } backfill)
        {
            return null;
        }

        var barred = qualifying.SelectMany(s => s.Overrides)
            .Where(o => o.Kind == OverrideKind.Clear && o.Applied)
            .Select(o => o.BowlerId)
            .Concat(_pointsListOverrides.Where(o => o.Kind == OverrideKind.Clear).Select(o => o.BowlerId))
            .ToHashSet();
        inField.UnionWith(adds.Select(o => o.BowlerId));

        entries.AddRange(BackfillComputation.Compute(open, inField, barred, facts.MembersOn(asOf), backfill.Points));

        return new PointsListComputation(asOf, entries, effects);
    }

    private DateOnly? FinalsStart(AdvancementFacts facts)
        => FirstFinalsStage is { } finals && facts.Tournaments.TryGetValue(finals.TournamentId, out var tournament)
            ? tournament.StartDate
            : null;

    private void SetPointsListComputed(DateTimeOffset now)
    {
        PointsListStatus = StageStatus.Computed;
        PointsListComputedAt = now;
        PointsListOfficialAt = null;
        PointsListIsStale = false;
    }

    private void SetPointsListOfficial(DateTimeOffset now)
    {
        PointsListStatus = StageStatus.Official;
        PointsListOfficialAt = now;
    }

    private void MarkPointsListStale(FoldTrace trace)
    {
        if (PointsListIsStale || PointsListStatus == StageStatus.Pending)
        {
            return;
        }

        PointsListIsStale = true;
        trace.Changed = true;
    }
}