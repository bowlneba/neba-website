namespace Neba.Api.Contracts.Series.EditPayouts;

/// <summary>Corrected amounts for saved payouts. A position left out keeps its amount.</summary>
public sealed record EditPayoutsInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>One row per payout to correct.</summary>
    public required IReadOnlyList<SeriesPayoutAmountInput> Amounts { get; init; }
}
