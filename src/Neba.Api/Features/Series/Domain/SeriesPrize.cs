using ErrorOr;

namespace Neba.Api.Features.Series.Domain;

/// <summary>The prize amount for one Series Position.</summary>
public sealed class SeriesPrize
{
    /// <summary>The Series Position.</summary>
    public required int Position { get; init; }

    /// <summary>The amount. Zero is valid.</summary>
    public decimal Amount { get; private set; }

    private SeriesPrize()
    { }

    internal static ErrorOr<SeriesPrize> Create(int position, decimal amount)
    {
        if (!SeriesPayoutRules.IsValidPosition(position))
        {
            return SeriesPayoutErrors.PositionInvalid;
        }

        var created = new SeriesPrize { Position = position };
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
}
