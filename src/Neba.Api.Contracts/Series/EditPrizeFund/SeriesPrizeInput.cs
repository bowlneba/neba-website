namespace Neba.Api.Contracts.Series.EditPrizeFund;

/// <summary>One prize amount.</summary>
public sealed record SeriesPrizeInput
{
    /// <summary>The Series Position, 1 to 200.</summary>
    /// <example>1</example>
    public required int Position { get; init; }

    /// <summary>The amount, 0 to 99999.99.</summary>
    /// <example>500.00</example>
    public required decimal Amount { get; init; }
}
