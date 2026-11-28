using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series.Domain;

public sealed partial class Series
{
    /// <summary>The tournament whose end date the point list uses. Null means the last Qualifying tournament.</summary>
    public TournamentId? PointsListTournamentId { get; private set; }

    /// <summary>The point list's state. It sits between the Qualifying Stages and the Survivor Stages.</summary>
    public StageStatus PointsListStatus { get; internal set; } = StageStatus.Pending;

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

    /// <summary>Why the point list cannot be made Official, or null when it can.</summary>
    public Error? MakePointsListOfficialBlocker()
    {
        if (PointsListStatus != StageStatus.Computed)
        {
            return SeriesAdvancementErrors.PointsListNotComputed;
        }

        if (PointsListIsStale)
        {
            return SeriesAdvancementErrors.PointsListStale;
        }

        var unofficial = SeriesAdvancementRules.FirstUnofficialEarlierOrder(
            _stages.Select(s => (s.Order, s.Status)), (LastQualifyingStage?.Order ?? 0) + 1);

        return unofficial is { } order ? SeriesAdvancementErrors.OfficialEarlierStageNotOfficial(order) : null;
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
        bool confirmResetOfficial, int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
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

        var confirmation = ConfirmationNeeded(last.Order + 1, PointsListStatus == StageStatus.Official, confirmResetOfficial);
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
        if (target.IsError)
        {
            return target.Errors;
        }

        if (_fieldEntries.Exists(e => e.BowlerId == bowlerId))
        {
            return SeriesAdvancementErrors.BowlerAlreadyInField;
        }

        return _pointsListOverrides.Exists(o => o.BowlerId == bowlerId)
            ? SeriesAdvancementErrors.OverrideExists
            : ApplyPointsListOverride(OverrideKind.Add, bowlerId, points, reason, createdBy, facts, now);
    }

    /// <summary>Removes a bowler the calculation put on the point list and bars them from it, then recomputes inline.</summary>
    public ErrorOr<AdvanceResult> ClearFromPointsList(
        BowlerId bowlerId, string reason, string createdBy,
        int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var target = PointsListOverrideTarget(expectedVersion);
        if (target.IsError)
        {
            return target.Errors;
        }

        if (_pointsListOverrides.Exists(o => o.BowlerId == bowlerId))
        {
            return SeriesAdvancementErrors.OverrideExists;
        }

        return _fieldEntries.Exists(e => e.IsBackfill && e.BowlerId == bowlerId)
            ? ApplyPointsListOverride(OverrideKind.Clear, bowlerId, null, reason, createdBy, facts, now)
            : SeriesAdvancementErrors.BowlerNotInSlot;
    }

    /// <summary>Removes a pick and recomputes inline. A missing pick returns success, so a retry never conflicts.</summary>
    public ErrorOr<AdvanceResult> RemovePointsListOverride(
        StageOverrideId overrideId, int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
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

        var trace = new FoldTrace { Changed = true };
        FoldFromPointsList(FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    private ErrorOr<Success> PointsListOverrideTarget(int expectedVersion)
    {
        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        return PointsListStatus == StageStatus.Computed
            ? Result.Success
            : SeriesAdvancementErrors.PointsListNotEditable(PointsListStatus);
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

        var trace = new FoldTrace { Changed = true, OverrideId = created.Value.Id };
        FoldFromPointsList(FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    private void FoldFromPointsList(FoldMode mode, AdvancementFacts facts, DateTimeOffset now, FoldTrace trace)
    {
        if (LastQualifyingStage is { } last && EvaluatePointsList(mode, facts, now, trace))
        {
            Fold(last.Order + 1, mode, facts, now, trace);
        }
    }

    // Returns false when the walk must stop.
    private bool EvaluatePointsList(FoldMode mode, AdvancementFacts facts, DateTimeOffset now, FoldTrace trace)
    {
        var computation = ComputePointsList(facts);

        if (computation is null)
        {
            if (PointsListStatus == StageStatus.Pending)
            {
                return false;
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

            return true;
        }

        var same = BackfillAsOf == computation.AsOf
            && SameSet(StoredDrafts(null), computation.Entries, d => d.BowlerId)
            && _pointsListOverrides.OrderBy(o => o.Id).Select(o => new OverrideEffect(o.Id, o.Applied))
                .SequenceEqual(computation.Effects.OrderBy(e => e.OverrideId));

        if (PointsListStatus == StageStatus.Official && mode == FoldMode.KeepOfficial)
        {
            if (!same)
            {
                MarkPointsListStale(trace);
            }

            return true;
        }

        if (PointsListStatus == StageStatus.Pending || !same
            || (mode == FoldMode.ResetOfficial && PointsListStatus == StageStatus.Official))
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
        else if (PointsListIsStale)
        {
            PointsListIsStale = false;
            trace.Changed = true;
        }

        return true;
    }

    private sealed record PointsListComputation(
        DateOnly AsOf, IReadOnlyList<FieldEntryDraft> Entries, IReadOnlyList<OverrideEffect> Effects);

    // Null when the list cannot be calculated: a Qualifying Stage is pending, or the points are not ready.
    private PointsListComputation? ComputePointsList(AdvancementFacts facts)
    {
        var qualifying = Ordered().Where(s => s.Kind == StageKind.Qualifying).ToList();

        if (qualifying.Count == 0 || qualifying.Exists(s => s.Status == StageStatus.Pending)
            || !facts.Tournaments.TryGetValue(qualifying[^1].TournamentId, out var lastTournament))
        {
            return null;
        }

        var asOf = facts.Backfill?.AsOf ?? lastTournament.EndDate;
        var inField = BowlersQualifiedBefore(int.MaxValue);

        var adds = _pointsListOverrides.Where(o => o.Kind == OverrideKind.Add && !inField.Contains(o.BowlerId)).ToList();
        var effects = _pointsListOverrides
            .Select(o => new OverrideEffect(o.Id, !inField.Contains(o.BowlerId)))
            .ToList();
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
