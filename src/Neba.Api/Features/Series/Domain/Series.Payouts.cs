using ErrorOr;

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

        return Finish(new FoldTrace { Changed = true, PayoutOnly = true });
    }
}
