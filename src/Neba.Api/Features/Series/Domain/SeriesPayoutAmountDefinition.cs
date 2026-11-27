namespace Neba.Api.Features.Series.Domain;

/// <summary>An amount for one saved or about-to-be-saved payout.</summary>
public sealed record SeriesPayoutAmountDefinition
{
    /// <summary>The Series Position; for a finalist, the finishing position.</summary>
    public required int Position { get; init; }

    /// <summary>The amount to pay.</summary>
    public required decimal Amount { get; init; }
}
