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
        var problems = Problems(position, amount);
        if (problems.Count > 0)
        {
            return problems;
        }

        return new SeriesPayout { Position = position, BowlerId = bowlerId, Amount = amount };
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

    internal void MoveTo(BowlerId bowlerId)
        => BowlerId = bowlerId;
}