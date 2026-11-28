namespace Neba.Api.Contracts.Series;

/// <summary>An amount for one payout.</summary>
public sealed record SeriesPayoutAmountInput
{
    /// <summary>The Series Position, 1 to 200.</summary>
    /// <example>7</example>
    public required int Position { get; init; }

    /// <summary>The amount, 0 to 99999.99.</summary>
    /// <example>175.00</example>
    public required decimal Amount { get; init; }
}
