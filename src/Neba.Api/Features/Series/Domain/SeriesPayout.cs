using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Series.Domain;

/// <summary>A saved payout. It belongs to a position; a replacement moves it to another bowler.</summary>
public sealed class SeriesPayout
{
    /// <summary>The Series Position; for a finalist, the Finale finishing position.</summary>
    public required int Position { get; init; }

    /// <summary>The payee.</summary>
    public BowlerId BowlerId { get; private set; }

    internal Bowler Bowler { get; init; } = null!;

    /// <summary>The amount paid.</summary>
    public decimal Amount { get; private set; }

    private SeriesPayout()
    { }

    internal static ErrorOr<SeriesPayout> Create(int position, BowlerId bowlerId, decimal amount)
    {
        if (!SeriesPayoutRules.IsValidPosition(position))
        {
            return SeriesPayoutErrors.PositionInvalid;
        }

        var created = new SeriesPayout { Position = position, BowlerId = bowlerId };
        var changed = created.ChangeAmount(amount);

        return changed.IsError ? changed.Errors : created;
    }

    internal ErrorOr<Updated> ChangeAmount(decimal amount)
    {
        if (!SeriesPayoutRules.IsValidAmount(amount))
        {
            return SeriesPayoutErrors.AmountInvalid;
        }

        Amount = amount;

        return Result.Updated;
    }

    internal void MoveTo(BowlerId bowlerId)
        => BowlerId = bowlerId;
}
