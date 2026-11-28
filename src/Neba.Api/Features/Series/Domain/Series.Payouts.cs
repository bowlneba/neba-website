using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Series.Domain;

public sealed partial class Series
{
    private readonly List<SeriesPrize> _prizeFund = [];

    /// <summary>The prize fund.</summary>
    public IReadOnlyCollection<SeriesPrize> PrizeFund
        => _prizeFund.AsReadOnly();

    private readonly List<SeriesPayout> _payouts = [];

    /// <summary>The saved payouts.</summary>
    public IReadOnlyCollection<SeriesPayout> Payouts
        => _payouts.AsReadOnly();

    /// <summary>When the Finale became Official. On the Series because <see cref="Finale"/> is replaced on every edit.</summary>
    public DateTimeOffset? FinaleOfficialAt { get; private set; }

    /// <summary>Replaces the whole prize fund. Saved payouts never change.</summary>
    public ErrorOr<AdvanceResult> SetPrizeFund(
        IReadOnlyList<SeriesPrizeDefinition> amounts, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(amounts);

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        List<Error> invalid = [];
        if (amounts.Any(a => !SeriesPayoutRules.IsValidPosition(a.Position)))
        {
            invalid.Add(SeriesPayoutErrors.PositionInvalid);
        }

        if (amounts.Any(a => !SeriesPayoutRules.IsValidAmount(a.Amount)))
        {
            invalid.Add(SeriesPayoutErrors.AmountInvalid);
        }

        if (amounts.DistinctBy(a => a.Position).Count() != amounts.Count)
        {
            invalid.Add(SeriesPayoutErrors.DuplicatePosition);
        }

        if (invalid.Count > 0)
        {
            return invalid;
        }

        var submitted = amounts.ToDictionary(a => a.Position, a => a.Amount);

        if (_prizeFund.Count == submitted.Count
            && _prizeFund.TrueForAll(a => submitted.TryGetValue(a.Position, out var amount) && amount == a.Amount))
        {
            return AdvanceResult.None;
        }

        // Sync on position: update in place, never delete and re-add one key in one save.
        _prizeFund.RemoveAll(a => !submitted.ContainsKey(a.Position));

        foreach (var (position, amount) in submitted)
        {
            var existing = _prizeFund.Find(a => a.Position == position);
            if (existing is null)
            {
                _prizeFund.Add(SeriesPrize.Create(position, amount).Value);
            }
            else
            {
                _ = existing.ChangeAmount(amount).Value;
            }
        }

        // The fund is public, so saving it evicts the public read.
        return Finish(new FoldTrace { Changed = true, PayoutOnly = true, PayoutsOrStandingsChanged = true });
    }

    /// <summary>Corrects saved payouts, for example to split a tie. The prize fund does not change.</summary>
    public ErrorOr<AdvanceResult> SetPayoutAmounts(IReadOnlyList<SeriesPayoutAmountDefinition> amounts, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(amounts);

        var invalid = ValidatePayoutAmounts(amounts);
        if (invalid.Count > 0)
        {
            return invalid;
        }

        var unpaid = amounts.Where(a => !_payouts.Exists(p => p.Position == a.Position))
            .Select(a => a.Position).Order().ToArray();
        var changed = amounts.Where(a => _payouts.Exists(p => p.Position == a.Position && p.Amount != a.Amount)).ToList();

        if (unpaid.Length == 0 && changed.Count == 0)
        {
            return AdvanceResult.None; // before the version check, so a retry never conflicts
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (unpaid.Length > 0)
        {
            return SeriesPayoutErrors.NotPaid(unpaid);
        }

        foreach (var amount in changed)
        {
            _ = _payouts.Single(p => p.Position == amount.Position).ChangeAmount(amount.Amount).Value;
        }

        return Finish(new FoldTrace
        {
            Changed = true,
            PayoutOnly = true,
            PayoutsOrStandingsChanged = true,
            PayoutsSaved = changed.Count,
        });
    }

    /// <summary>Swaps a finalist with a bowler below the cut. Swapping the same two back undoes it.</summary>
    public ErrorOr<AdvanceResult> ReplaceFinalist(BowlerId outgoingBowlerId, BowlerId incomingBowlerId, int expectedVersion)
    {
        if (Finale is null)
        {
            return SeriesPayoutErrors.NoFinale;
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (FindPlacementStage()?.Status != StageStatus.Official)
        {
            return SeriesPayoutErrors.PlacementNotOfficial;
        }

        if (FinaleOfficialAt is not null)
        {
            return SeriesPayoutErrors.FinaleAlreadyOfficial;
        }

        var outgoing = _positions.Find(p => p.BowlerId == outgoingBowlerId);
        var incoming = _positions.Find(p => p.BowlerId == incomingBowlerId);
        if (outgoing is null || incoming is null)
        {
            return SeriesPayoutErrors.BowlerNotPositioned;
        }

        if (outgoing.IsFinalist != true)
        {
            return SeriesPayoutErrors.OutgoingNotFinalist;
        }

        if (incoming.IsFinalist == true)
        {
            return SeriesPayoutErrors.IncomingAlreadyFinalist;
        }

        var finalistPosition = outgoing.Position;
        var belowCutPosition = incoming.Position;
        var payout = _payouts.Find(p => p.Position == belowCutPosition);

        outgoing.TakePlace(belowCutPosition, isFinalist: false);
        incoming.TakePlace(finalistPosition, isFinalist: true);
        payout?.MoveTo(outgoing.BowlerId); // the payout stays with its position

        foreach (var position in _positions)
        {
            position.SetFinalePosition(null);
        }

        return Finish(new FoldTrace { Changed = true, PayoutOnly = true, PayoutsOrStandingsChanged = true });
    }

    /// <summary>Records the finalists' finishing order. It is not public until the Finale is Official.</summary>
    public ErrorOr<AdvanceResult> SetFinaleOrder(
        IReadOnlyList<BowlerId> bowlerIds, bool confirmChangeOfficial, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(bowlerIds);

        if (Finale is null)
        {
            return SeriesPayoutErrors.NoFinale;
        }

        var current = _positions.Where(p => p.FinalePosition is not null)
            .OrderBy(p => p.FinalePosition)
            .Select(p => p.BowlerId);

        if (bowlerIds.Count > 0 && current.SequenceEqual(bowlerIds))
        {
            return AdvanceResult.None; // before the version check, so a retry never conflicts
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        if (FindPlacementStage()?.Status != StageStatus.Official)
        {
            return SeriesPayoutErrors.PlacementNotOfficial;
        }

        if (bowlerIds.Any(id => !_positions.Exists(p => p.BowlerId == id)))
        {
            return SeriesPayoutErrors.BowlerNotPositioned;
        }

        var finalists = _positions.Where(p => p.IsFinalist == true).Select(p => p.BowlerId).ToHashSet();
        if (bowlerIds.Count != finalists.Count || !finalists.SetEquals(bowlerIds))
        {
            return SeriesPayoutErrors.NotCurrentFinalists;
        }

        var trace = new FoldTrace { Changed = true, PayoutOnly = true };

        if (FinaleOfficialAt is not null)
        {
            if (!confirmChangeOfficial)
            {
                return SeriesPayoutErrors.OrderConfirmationRequired;
            }

            var finalistCount = Finale.FinalistCount;
            trace.PayoutsCleared = _payouts.RemoveAll(p => p.Position <= finalistCount);
            trace.PayoutsOrStandingsChanged = true;
            FinaleOfficialAt = null;
        }

        for (var index = 0; index < bowlerIds.Count; index++)
        {
            _positions.Single(p => p.BowlerId == bowlerIds[index]).SetFinalePosition(index + 1);
        }

        return Finish(trace);
    }

    /// <summary>Marks the Finale Official and saves the finalists' payouts; <c>amounts</c> overrides the prize fund. Doing it again does nothing.</summary>
    public ErrorOr<AdvanceResult> MakeFinaleOfficial(
        int expectedVersion, DateTimeOffset now, IReadOnlyList<SeriesPayoutAmountDefinition>? amounts = null)
    {
        if (Finale is null)
        {
            return SeriesPayoutErrors.NoFinale;
        }

        if (FinaleOfficialAt is not null)
        {
            return RepeatedMark(amounts ?? []); // before the version check
        }

        var version = EnsureVersion(expectedVersion);
        if (version.IsError)
        {
            return version.Errors;
        }

        var placement = FindPlacementStage();
        var finalists = _positions.Where(p => p.IsFinalist == true).ToList();

        if (SeriesPayoutRules.MakeFinaleOfficialBlocker(
                placement?.Status == StageStatus.Official,
                placement?.IsStale == true,
                finalists.Count > 0 && finalists.TrueForAll(p => p.FinalePosition is not null)) is { } blocker)
        {
            return blocker;
        }

        var trace = new FoldTrace { Changed = true, PayoutOnly = true, PayoutsOrStandingsChanged = true };

        var saved = SavePayouts([.. finalists.Select(p => (p.FinalePosition!.Value, p.BowlerId))], amounts ?? [], trace);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        FinaleOfficialAt = now;

        return Finish(trace);
    }

    private static List<Error> ValidatePayoutAmounts(IReadOnlyList<SeriesPayoutAmountDefinition> amounts)
    {
        List<Error> invalid = [];
        if (amounts.Any(a => !SeriesPayoutRules.IsValidPosition(a.Position)))
        {
            invalid.Add(SeriesPayoutErrors.PositionInvalid);
        }

        if (amounts.Any(a => !SeriesPayoutRules.IsValidAmount(a.Amount)))
        {
            invalid.Add(SeriesPayoutErrors.AmountInvalid);
        }

        if (amounts.DistinctBy(a => a.Position).Count() != amounts.Count)
        {
            invalid.Add(SeriesPayoutErrors.DuplicatePosition);
        }

        return invalid;
    }

    // Overrides on a mark that already happened: the same amounts are a retry, different ones must not vanish.
    private ErrorOr<AdvanceResult> RepeatedMark(IReadOnlyList<SeriesPayoutAmountDefinition> amounts)
    {
        var different = amounts.Where(a => !_payouts.Exists(p => p.Position == a.Position && p.Amount == a.Amount))
            .Select(a => a.Position).Order().ToArray();

        return different.Length > 0 ? SeriesPayoutErrors.AlreadySaved(different) : AdvanceResult.None;
    }

    private SeriesStage? FindPlacementStage()
        => _stages.Find(s => s.Kind == StageKind.Placement);

    // All or nothing: nothing is added unless every payee's position has an amount.
    private ErrorOr<Success> SavePayouts(
        IReadOnlyList<(int Position, BowlerId BowlerId)> payees,
        IReadOnlyList<SeriesPayoutAmountDefinition> overrides,
        FoldTrace trace)
    {
        var invalid = ValidatePayoutAmounts(overrides);
        if (invalid.Count > 0)
        {
            return invalid;
        }

        var notSettled = overrides.Where(o => !payees.Any(p => p.Position == o.Position))
            .Select(o => o.Position).Order().ToArray();
        if (notSettled.Length > 0)
        {
            return SeriesPayoutErrors.NotSettledHere(notSettled);
        }

        var missing = payees.Where(p => !_prizeFund.Exists(a => a.Position == p.Position))
            .Select(p => p.Position).Order().ToArray();
        if (missing.Length > 0)
        {
            return SeriesPayoutErrors.AmountsMissing(missing);
        }

        var created = payees
            .Select(p => SeriesPayout.Create(
                p.Position,
                p.BowlerId,
                overrides.FirstOrDefault(o => o.Position == p.Position)?.Amount
                    ?? _prizeFund.Single(a => a.Position == p.Position).Amount))
            .ToList();

        var errors = created.Where(c => c.IsError).SelectMany(c => c.Errors).ToList();
        if (errors.Count > 0)
        {
            return errors;
        }

        _payouts.AddRange(created.Select(c => c.Value));
        trace.PayoutsSaved += created.Count;

        return Result.Success;
    }

    // What an Official Placement Stage carries. A Recompute names these before it clears them.
    private List<string> PlacementCommitments()
    {
        List<string> commitments = [];

        if (_payouts.Count > 0)
        {
            commitments.Add(_payouts.Count == 1 ? "1 saved payout" : $"{_payouts.Count} saved payouts");
        }

        if (_positions.Exists(p => p.Position != p.ComputedPosition))
        {
            commitments.Add("the finalist replacements");
        }

        if (_positions.Exists(p => p.FinalePosition is not null))
        {
            commitments.Add("the Finale finishing order");
        }

        if (FinaleOfficialAt is not null)
        {
            commitments.Add("the Finale's Official mark");
        }

        return commitments;
    }

    private void ClearPlacementCommitments(FoldTrace trace)
    {
        trace.PayoutsCleared += _payouts.Count;
        trace.PayoutsOrStandingsChanged = true;

        _payouts.Clear();
        FinaleOfficialAt = null;

        foreach (var position in _positions)
        {
            position.ResetToComputed(Finale?.FinalistCount);
        }
    }
}
