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
        var problems = Problems(position, amount);
        if (problems.Count > 0)
        {
            return problems;
        }

        return new SeriesPrize { Position = position, Amount = amount };
    }

    /// <summary>What is wrong with the position and amount. Empty when both are valid.</summary>
    internal static List<Error> Problems(int position, decimal amount)
    {
        List<Error> problems = [];
        if (!SeriesPayoutRules.IsValidPosition(position))
        {
            problems.Add(SeriesPayoutErrors.PositionInvalid);
        }

        if (!SeriesPayoutRules.IsValidAmount(amount))
        {
            problems.Add(SeriesPayoutErrors.AmountInvalid);
        }

        return problems;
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