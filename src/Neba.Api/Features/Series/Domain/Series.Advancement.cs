using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series.Domain;

public sealed partial class Series
{
    // Whether a Fold leaves Official Stages alone or recomputes them.
    private enum FoldMode
    {
        KeepOfficial,
        ResetOfficial,
    }

    private sealed class FoldTrace
    {
        public bool Changed { get; set; }
        public bool StatusChanged { get; set; }
        public StageOverrideId? OverrideId { get; set; }
        public PointsListOverrideId? PointsListOverrideId { get; set; }
        public bool PayoutsOrStandingsChanged { get; set; }
        public bool PrizeFundChanged { get; set; }
        public bool ComputedNothing { get; set; }
        public int PayoutsSaved { get; set; }
        public int PayoutsCleared { get; set; }
        public string? PlacementPlayProblem { get; set; }
        public List<SeriesStageId> Computed { get; } = [];
        public List<SeriesStageId> Stale { get; } = [];
        public List<SeriesStageId> Official { get; } = [];
    }

    /// <summary>The last Qualifying Stage. The Backfill belongs to it.</summary>
    public SeriesStage? LastQualifyingStage
        => Ordered().LastOrDefault(stage => stage.Kind == StageKind.Qualifying);

    /// <summary>True when a Survivor Stage resolved to the squad.</summary>
    public bool HasStageResolvedTo(SquadId squadId)
        => _stages.Exists(stage => stage.Kind == StageKind.Survivor && stage.SquadDesignation?.SquadId == squadId);

    /// <summary>True when the tournament is the Placement Stage's, which orders bowlers by their squad scores.</summary>
    public bool HasPlacementStageFor(TournamentId tournamentId)
        => _stages.Exists(stage => stage.Kind == StageKind.Placement && stage.TournamentId == tournamentId);

    // ---------- entry points ----------

    /// <summary>
    /// Event entry. Re-evaluates the Stage linked to the tournament (or the point list it dates) and every later Stage in order: it resolves a Survivor
    /// squad, computes a Pending Stage that may compute, replaces a Computed Stage's output when it changed, and marks an
    /// Official Stage Stale when a dry compute differs (it never rewrites it). Writing nothing leaves <see cref="Version"/> alone.
    /// </summary>
    public AdvanceResult Advance(TournamentId tournamentId, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var stage = _stages.Find(s => s.TournamentId == tournamentId);
        if (stage is null && PointsListTournamentId != tournamentId)
        {
            return AdvanceResult.None;
        }

        var trace = new FoldTrace();

        // A chosen points tournament is checked against the later Stages' dates, so a change to one of them reaches the list.
        // Past the guard above, a null stage means the points tournament is the one that changed.
        if (stage is null || (PointsListTournamentId is not null && stage.Order > (LastQualifyingStage?.Order ?? 0)))
        {
            FoldFromPointsList(FoldMode.KeepOfficial, facts, now, trace);
        }
        else
        {
            Fold(stage.Order, FoldMode.KeepOfficial, facts, now, trace);
        }

        return Finish(trace);
    }

    /// <summary>
    /// Forced fold from a Stage to the end. Official Stages in the range need <paramref name="reset"/> confirmed; they
    /// reset to Computed and lose Stale. An Official Stage that can no longer compute resets to Computed and stays Stale. A recompute that changes nothing writes nothing.
    /// </summary>
    public ErrorOr<AdvanceResult> Recompute(
        SeriesStageId fromStageId, OfficialReset reset, int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var stage = _stages.Find(s => s.Id == fromStageId);
        if (stage is null)
        {
            return SeriesAdvancementErrors.StageNotFound(fromStageId);
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        var reachedPointsList = stage.Order <= (LastQualifyingStage?.Order ?? 0) ? PointsListStatus : null;

        if (ConfirmationNeeded(stage.Order, reachedPointsList, reset) is { } confirmation)
        {
            return confirmation;
        }

        var trace = new FoldTrace();
        Fold(stage.Order, FoldMode.ResetOfficial, facts, now, trace);

        return Finish(trace);
    }

    /// <summary>
    /// Marks a reviewed Stage Official. The Placement Stage also saves its payouts; <paramref name="amounts"/> overrides the
    /// prize fund. A Stage that is already Official is left alone, and refused when the amounts differ from what was paid.
    /// See <see cref="SeriesAdvancementRules.MakeOfficialBlocker"/> for when a Stage cannot be made Official.
    /// </summary>
    public ErrorOr<AdvanceResult> MakeOfficial(
        SeriesStageId stageId, int expectedVersion, DateTimeOffset now, IReadOnlyList<SeriesPayoutAmountDefinition>? amounts = null)
    {
        var stage = _stages.Find(s => s.Id == stageId);
        if (stage is null)
        {
            return SeriesAdvancementErrors.StageNotFound(stageId);
        }

        if (stage.Status == StageStatus.Official)
        {
            return RepeatedMark(amounts ?? []); // before the version check, so a retry never conflicts
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (MakeOfficialBlocker(stage) is { } blocker)
        {
            return blocker;
        }

        if (stage.Kind != StageKind.Placement && amounts is { Count: > 0 })
        {
            return SeriesPayoutErrors.NotSettledHere([.. amounts.Select(a => a.Position).Order()]);
        }

        var trace = new FoldTrace { Changed = true, StatusChanged = true };

        if (stage.Kind == StageKind.Placement)
        {
            var payees = _positions
                .Where(p => SeriesPayoutRules.SettledBy(p.Position, Finale?.FinalistCount) == PayoutStep.Placement)
                .Select(p => (p.Position, p.BowlerId))
                .ToList();

            var saved = SavePayouts(payees, amounts ?? [], trace);
            if (saved.IsError)
            {
                return saved.Errors;
            }

            trace.PayoutsOrStandingsChanged = true; // standings go public even when nothing is paid
        }

        stage.MarkOfficial(now);
        trace.Official.Add(stage.Id);

        return Finish(trace);
    }

    /// <summary>Why the Stage cannot be made Official, or null when it can. See <see cref="SeriesAdvancementRules.MakeOfficialBlocker"/>.</summary>
    public Error? MakeOfficialBlocker(SeriesStage stage)
    {
        ArgumentNullException.ThrowIfNull(stage);

        var firstUnofficialEarlier = SeriesAdvancementRules.FirstUnofficialEarlierOrder(
            _stages.Select(s => (s.Order, s.Status)), stage.Order);

        return SeriesAdvancementRules.MakeOfficialBlocker(
            stage.Status, stage.IsStale,
            awaitingPointsList: stage.Kind != StageKind.Qualifying && PointsListStatus != StageStatus.Official,
            firstUnofficialEarlier);
    }

    // reachedPointsList is the point list's status when the recompute reaches it, else null.
    private Error? ConfirmationNeeded(int fromOrder, StageStatus? reachedPointsList, OfficialReset reset)
    {
        var resetsPointsList = reachedPointsList == StageStatus.Official;
        var officialOrders = _stages
            .Where(s => s.Order >= fromOrder && s.Status == StageStatus.Official)
            .Select(s => s.Order).Order().ToList();

        if (reset == OfficialReset.Confirmed || (officialOrders.Count == 0 && !resetsPointsList))
        {
            return null;
        }

        var reachesOfficialPlacement = _stages.Exists(s => s.Order >= fromOrder
            && s.Kind == StageKind.Placement && s.Status == StageStatus.Official);

        return SeriesAdvancementErrors.ConfirmationRequired(
            officialOrders,
            reachesOfficialPlacement ? PlacementCommitments() : [],
            resetsPointsList ? PointsListReset.Included : PointsListReset.NotAffected);
    }

    // ---------- squad ----------

    /// <summary>
    /// Sets the Survivor Stage's squad, then re-evaluates from that Stage. Allowed in any status: an Official Stage that
    /// lost its squad needs this before an admin recompute can reset it.
    /// </summary>
    public ErrorOr<AdvanceResult> PickSquad(
        SeriesStageId stageId, SquadId squadId, int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var stage = _stages.Find(s => s.Id == stageId);
        if (stage is null)
        {
            return SeriesAdvancementErrors.StageNotFound(stageId);
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (stage.Kind != StageKind.Survivor)
        {
            return SeriesAdvancementErrors.StageNotSurvivor;
        }

        if (!facts.Tournaments.TryGetValue(stage.TournamentId, out var tournament)
            || !tournament.Squads.Any(s => s.SquadId == squadId))
        {
            return SeriesAdvancementErrors.SquadNotInTournament;
        }

        if (stage.SquadDesignation?.SquadId == squadId)
        {
            return AdvanceResult.None;
        }

        stage.ResolveSquad(squadId);

        var trace = new FoldTrace { Changed = true };
        Fold(stage.Order, FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    // ---------- overrides ----------

    /// <summary>Adds a bowler who has a placed result row (Place above 0) in the Stage's tournament, then recomputes inline.</summary>
    public ErrorOr<AdvanceResult> AddOverride(
        SeriesStageId stageId, BowlerId bowlerId, string reason, string createdBy,
        int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var target = OverrideTarget(stageId, expectedVersion);
        if (target.IsError)
        {
            return target.Errors;
        }

        var stage = target.Value;

        var hasResultRow = facts.Tournaments.TryGetValue(stage.TournamentId, out var tournament)
            && tournament.Results.Any(row => row.BowlerId == bowlerId && row.Place > 0);

        return (hasResultRow, _fieldEntries.Exists(e => e.BowlerId == bowlerId), stage.Overrides.Any(o => o.BowlerId == bowlerId)) switch
        {
            (false, _, _) => SeriesAdvancementErrors.NoResultRow,
            (_, true, _) => SeriesAdvancementErrors.BowlerAlreadyInField,
            (_, _, true) => SeriesAdvancementErrors.OverrideExists,
            _ => ApplyOverride(stage, OverrideKind.Add, bowlerId, reason, createdBy, facts, now),
        };
    }

    /// <summary>Vacates the slot a bowler holds in the Stage and bars the bowler from the Backfill, then recomputes inline.</summary>
    public ErrorOr<AdvanceResult> ClearSlot(
        SeriesStageId stageId, BowlerId bowlerId, string reason, string createdBy,
        int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var target = OverrideTarget(stageId, expectedVersion);
        if (target.IsError)
        {
            return target.Errors;
        }

        var stage = target.Value;

        var holdsSlot = _fieldEntries.Exists(e => e.SourceStageId == stage.Id && !e.ViaOverride && e.BowlerId == bowlerId);

        return (stage.Overrides.Any(o => o.BowlerId == bowlerId), holdsSlot) switch
        {
            (true, _) => SeriesAdvancementErrors.OverrideExists,
            (_, false) => SeriesAdvancementErrors.BowlerNotInSlot,
            _ => ApplyOverride(stage, OverrideKind.Clear, bowlerId, reason, createdBy, facts, now),
        };
    }

    /// <summary>
    /// Removes an override and recomputes inline. A missing override returns success before the version check, so a retry
    /// never conflicts.
    /// </summary>
    public ErrorOr<AdvanceResult> RemoveOverride(
        SeriesStageId stageId, StageOverrideId overrideId, int expectedVersion, AdvancementFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var stage = _stages.Find(s => s.Id == stageId);
        if (stage is null)
        {
            return SeriesAdvancementErrors.StageNotFound(stageId);
        }

        var existing = stage.Overrides.FirstOrDefault(o => o.Id == overrideId);
        if (existing is null)
        {
            return AdvanceResult.None;
        }

        var target = OverrideTarget(stageId, expectedVersion);
        if (target.IsError)
        {
            return target.Errors;
        }

        stage.RemoveOverride(existing);

        var trace = new FoldTrace { Changed = true };
        Fold(stage.Order, FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    private ErrorOr<AdvanceResult> ApplyOverride(
        SeriesStage stage, OverrideKind kind, BowlerId bowlerId, string reason, string createdBy,
        AdvancementFacts facts, DateTimeOffset now)
    {
        var created = StageOverride.Create(kind, bowlerId, reason, createdBy, now);
        if (created.IsError)
        {
            return created.Errors;
        }

        stage.AddOverride(created.Value);

        var trace = new FoldTrace { Changed = true, OverrideId = created.Value.Id };
        Fold(stage.Order, FoldMode.KeepOfficial, facts, now, trace);

        return Finish(trace);
    }

    // Checks in order: the Stage exists (404), the version matches (409), the Stage is Qualifying (422), the Stage is Computed (409).
    private ErrorOr<SeriesStage> OverrideTarget(SeriesStageId stageId, int expectedVersion)
    {
        var stage = _stages.Find(s => s.Id == stageId);
        if (stage is null)
        {
            return SeriesAdvancementErrors.StageNotFound(stageId);
        }

        var version = EnsureVersion(expectedVersion);

        return version.IsError
            ? version.Errors
            : stage switch
            {
                _ when stage.Kind != StageKind.Qualifying => SeriesAdvancementErrors.NotQualifyingStage,
                _ when stage.Status != StageStatus.Computed => SeriesAdvancementErrors.StageNotComputed(stage.Status),
                _ => stage,
            };
    }

    // ---------- the fold ----------

    private List<SeriesStage> Ordered()
        => [.. _stages.OrderBy(stage => stage.Order)];

    private AdvanceResult Finish(FoldTrace trace)
    {
        if (trace.Changed)
        {
            Version++;
        }

        return new AdvanceResult
        {
            Changed = trace.Changed,
            StatusChanged = trace.StatusChanged,
            ComputedStageIds = trace.Computed,
            StaleStageIds = trace.Stale,
            OfficialStageIds = trace.Official,
            OverrideId = trace.OverrideId,
            PointsListOverrideId = trace.PointsListOverrideId,
            PayoutsOrStandingsChanged = trace.PayoutsOrStandingsChanged,
            PrizeFundChanged = trace.PrizeFundChanged,
            ComputedNothing = trace.ComputedNothing,
            PayoutsSavedCount = trace.PayoutsSaved,
            PayoutsClearedCount = trace.PayoutsCleared,
            PlacementPlayProblem = trace.PlacementPlayProblem,
            Version = Version,
        };
    }

    // Walks the Stages from fromOrder in order. Each Stage reads the stored output of the Stages before it, which this
    // walk keeps current, so the result is a function of earlier output, results, overrides and facts.
    private void Fold(int fromOrder, FoldMode mode, AdvancementFacts facts, DateTimeOffset now, FoldTrace trace)
    {
        var ordered = Ordered();
        var previous = ordered.LastOrDefault(stage => stage.Order < fromOrder);

        foreach (var stage in ordered.Where(stage => stage.Order >= fromOrder))
        {
            if (!EvaluateStage(stage, previous, mode, facts, now, trace))
            {
                return; // a Pending Stage that cannot compute leaves every later Stage Pending
            }

            if (stage.Id == LastQualifyingStage?.Id)
            {
                EvaluatePointsList(mode, facts, now, trace);
            }

            previous = stage;
        }
    }

    // Returns false when the walk must stop.
    private bool EvaluateStage(
        SeriesStage stage, SeriesStage? previous, FoldMode mode, AdvancementFacts facts, DateTimeOffset now, FoldTrace trace)
    {
        facts.Tournaments.TryGetValue(stage.TournamentId, out var tournament);

        if (stage.Kind == StageKind.Survivor)
        {
            ResolveSquad(stage, tournament, trace);
        }

        if (!MayCompute(stage, previous, tournament))
        {
            return EvaluateUncomputable(stage, mode, now, trace);
        }

        if (stage.Kind == StageKind.Placement && facts.Placement.Problem is { } problem)
        {
            return EvaluatePlacementProblem(stage, mode, problem, trace);
        }

        var computation = ComputeStage(stage, facts, tournament!);
        var same = SameOutput(stage, computation);

        if (stage.Status == StageStatus.Official && mode == FoldMode.KeepOfficial)
        {
            if (!same)
            {
                MarkStale(stage, trace);
            }

            return true;
        }

        if (stage.Status == StageStatus.Pending || !same || (mode == FoldMode.ResetOfficial && stage.Status == StageStatus.Official))
        {
            ReplaceComputed(stage, computation, now, trace);
        }
        else if (stage.IsStale)
        {
            stage.ClearStale();
            trace.Changed = true;
        }

        return true;
    }

    // A Pending Stage that cannot compute stops the walk. Any other Stage keeps its stored output and goes Stale.
    private bool EvaluateUncomputable(SeriesStage stage, FoldMode mode, DateTimeOffset now, FoldTrace trace)
    {
        if (stage.Status == StageStatus.Pending)
        {
            return false;
        }

        if (mode == FoldMode.ResetOfficial && stage.Status == StageStatus.Official)
        {
            // The admin confirmed the reset, so the Stage stops being Official. With nothing to recompute from, its
            // stored output stays and the Stage is Stale.
            if (stage.Kind == StageKind.Placement)
            {
                ClearPlacementCommitments(trace);
            }

            stage.MarkComputed(now);
            trace.Changed = true;
            trace.StatusChanged = true;
        }

        MarkStale(stage, trace); // stored output can no longer be reproduced; it stays as it is
        return true;
    }

    // A placement problem stops the walk. An event never rewrites an Official Stage, so it skips the comparison instead,
    // rather than blocking the earlier changes this walk carries.
    private static bool EvaluatePlacementProblem(SeriesStage stage, FoldMode mode, string problem, FoldTrace trace)
    {
        if (mode == FoldMode.KeepOfficial && stage.Status == StageStatus.Official)
        {
            return true;
        }

        trace.PlacementPlayProblem = problem; // never fall back to place order
        return false;
    }

    private void ReplaceComputed(SeriesStage stage, StageComputation computation, DateTimeOffset now, FoldTrace trace)
    {
        var statusBefore = stage.Status;

        // Official reaches here only in ResetOfficial mode, so jobs never clear.
        if (statusBefore == StageStatus.Official && stage.Kind == StageKind.Placement)
        {
            ClearPlacementCommitments(trace);
        }

        ApplyComputation(stage, computation);
        stage.MarkComputed(now);

        trace.Changed = true;
        trace.StatusChanged |= statusBefore != StageStatus.Computed;
        trace.Computed.Add(stage.Id);
    }

    // A Stage may compute when its tournament is Completed or Truncated with at least one result row, the previous Stage is
    // not Pending, a non-Qualifying Stage has a computed point list behind it, and a Survivor Stage has a resolved squad that exists
    // and has at least one score row.
    private bool MayCompute(SeriesStage stage, SeriesStage? previous, StageTournamentResults? tournament)
    {
        return tournament?.Results.Count > 0
            && (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
            && (previous is null || previous.Status != StageStatus.Pending)
            && (stage.Kind == StageKind.Qualifying || PointsListStatus != StageStatus.Pending)
            && (stage.Kind != StageKind.Survivor
                || (stage.SquadDesignation?.SquadId is { } squadId
                    && tournament.Squads.FirstOrDefault(s => s.SquadId == squadId) is { Totals.Count: > 0 }));
    }

    private static void ResolveSquad(SeriesStage stage, StageTournamentResults? tournament, FoldTrace trace)
    {
        if (stage.SquadDesignation is not { } designation || tournament is null)
        {
            return;
        }

        var wasResolved = designation.SquadId is not null;

        if (designation.SquadId is { } current)
        {
            if (tournament.Squads.Any(s => s.SquadId == current))
            {
                return;
            }

            stage.UnresolveSquad(); // the squad vanished; fall through in case one with the same date and time exists now
            trace.Changed = true;
        }

        var matches = tournament.Squads
            .Where(s => s.LocalDate == designation.Date && ToMinute(s.LocalStartTime) == ToMinute(designation.StartTime))
            .ToList();

        if (matches.Count == 1)
        {
            stage.ResolveSquad(matches[0].SquadId);
            trace.Changed = true;
        }
        else if (wasResolved)
        {
            MarkStale(stage, trace);
        }
    }

    private static TimeOnly ToMinute(TimeOnly time)
        => new(time.Hour, time.Minute);

    private static void MarkStale(SeriesStage stage, FoldTrace trace)
    {
        if (stage.IsStale || stage.Status == StageStatus.Pending)
        {
            return;
        }

        stage.MarkStale();
        trace.Changed = true;
        trace.Stale.Add(stage.Id);
    }

    // ---------- compute ----------

    private StageComputation ComputeStage(SeriesStage stage, AdvancementFacts facts, StageTournamentResults tournament)
    {
        if (stage.Kind == StageKind.Qualifying)
        {
            return QualifyingComputation.Compute(
                stage, tournament, BowlersQualifiedBefore(stage.Order), facts.MembersOn(tournament.EndDate), stage.Overrides);
        }

        if (stage.Kind == StageKind.Survivor)
        {
            var squad = tournament.Squads.Single(s => s.SquadId == stage.SquadDesignation!.SquadId!.Value);

            return SurvivorComputation.Compute(stage, FieldEnteringStage(stage), squad);
        }

        return PlacementComputation.Compute(
            FieldEnteringStage(stage), tournament, facts.Placement, facts.SortNames, Finale?.FinalistCount);
    }

    private int VacanciesOf(SeriesStage stage)
        => SeriesAdvancementRules.Vacancies(
            stage.SlotCount ?? 0, _fieldEntries.Count(e => e.SourceStageId == stage.Id && !e.ViaOverride));

    private HashSet<BowlerId> BowlersQualifiedBefore(int order)
    {
        var earlierStageIds = _stages
            .Where(s => s.Kind == StageKind.Qualifying && s.Order < order)
            .Select(s => s.Id).ToHashSet();

        return [.. _fieldEntries
            .Where(e => e.SourceStageId is { } id && earlierStageIds.Contains(id))
            .Select(e => e.BowlerId)];
    }

    // Bowlers alive entering a non-Qualifying Stage: the previous Survivor Stage's advancers, else the whole Series Field.
    private List<BowlerId> FieldEnteringStage(SeriesStage stage)
    {
        var previousSurvivor = Ordered().LastOrDefault(s => s.Kind == StageKind.Survivor && s.Order < stage.Order);

        return previousSurvivor is null
            ? [.. _fieldEntries.Select(e => e.BowlerId)]
            : [.. previousSurvivor.SurvivorOutcomes.Where(o => o.Advanced).Select(o => o.BowlerId)];
    }

    // ---------- compare and write ----------

    private IEnumerable<FieldEntryDraft> StoredDrafts(SeriesStageId? source)
        => _fieldEntries.Where(e => e.SourceStageId == source).Select(e => e.ToDraft());

    private static bool SameSet<T>(IEnumerable<T> stored, IEnumerable<T> computed, Func<T, BowlerId> key)
        => stored.OrderBy(key).SequenceEqual(computed.OrderBy(key));

    private bool SameOutput(SeriesStage stage, StageComputation computed)
    {
        if (stage.Kind == StageKind.Survivor)
        {
            return SameSet(stage.SurvivorOutcomes.Select(o => o.ToDraft()), computed.Outcomes, d => d.BowlerId);
        }

        return stage.Kind == StageKind.Placement
            ? SameSet(_positions.Select(p => p.ToDraft(Finale?.FinalistCount)), computed.Positions, d => d.BowlerId)
            : stage.SlotCount == computed.SlotCount
                && SameSet(StoredDrafts(stage.Id), computed.Entries, d => d.BowlerId)
                && stage.Overrides.OrderBy(o => o.Id).Select(o => new OverrideEffect(o.Id, o.Applied))
                    .SequenceEqual(computed.OverrideEffects.OrderBy(e => e.OverrideId));
    }

    private void ApplyComputation(SeriesStage stage, StageComputation computed)
    {
        if (stage.Kind == StageKind.Survivor)
        {
            stage.ReplaceOutcomes(computed.Outcomes);
        }
        else if (stage.Kind == StageKind.Placement)
        {
            SyncPositions(computed.Positions);
        }
        else
        {
            stage.SetSlotCount(computed.SlotCount);
            SyncEntries(stage.Id, computed.Entries);

            foreach (var effect in computed.OverrideEffects)
            {
                stage.ApplyOverrideEffect(effect);
            }
        }
    }

    // Updates in place within the source (same bowler, same row), removes the rest, adds new ones. Never delete and re-add one
    // bowler inside a source, which the unique (series, bowler) index would punish.
    private void SyncEntries(SeriesStageId? source, IReadOnlyList<FieldEntryDraft> target)
    {
        var scope = _fieldEntries.Where(e => e.SourceStageId == source).ToList();

        foreach (var gone in scope.Where(e => target.All(d => d.BowlerId != e.BowlerId)))
        {
            _fieldEntries.Remove(gone);
        }

        foreach (var draft in target)
        {
            var existing = scope.Find(e => e.BowlerId == draft.BowlerId);
            if (existing is null)
            {
                _fieldEntries.Add(SeriesFieldEntry.Create(draft).Value);
            }
            else
            {
                _ = existing.Update(draft).Value;
            }
        }
    }

    // Composite key (series, bowler): update in place, so a bowler whose position changes is one UPDATE, not a delete and re-add.
    private void SyncPositions(IReadOnlyList<PositionDraft> target)
    {
        _positions.RemoveAll(p => target.All(d => d.BowlerId != p.BowlerId));

        foreach (var draft in target)
        {
            var existing = _positions.Find(p => p.BowlerId == draft.BowlerId);
            if (existing is null)
            {
                _positions.Add(SeriesPosition.Create(draft.BowlerId, draft.Position, draft.Bowled, draft.IsFinalist).Value);
            }
            else
            {
                _ = existing.Update(draft.Position, draft.Bowled, draft.IsFinalist).Value;
            }
        }
    }
}