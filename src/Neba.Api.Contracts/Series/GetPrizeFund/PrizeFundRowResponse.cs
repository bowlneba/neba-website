namespace Neba.Api.Contracts.Series.GetPrizeFund;

/// <summary>One prize fund row.</summary>
public sealed record PrizeFundRowResponse
{
    /// <summary>The position.</summary>
    /// <example>5</example>
    public required int Position { get; init; }

    /// <summary>The prize amount, or null when not set.</summary>
    /// <example>200.00</example>
    public decimal? Amount { get; init; }

    /// <summary>The saved payout, or null.</summary>
    public SavedPayoutResponse? Payout { get; init; }
}
