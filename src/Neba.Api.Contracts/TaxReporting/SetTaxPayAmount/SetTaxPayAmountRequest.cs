namespace Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

/// <summary>Adds or changes a bowler's pay for a year.</summary>
public sealed record SetTaxPayAmountRequest
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The amount.</summary>
    /// <example>{ "amount": 1500.00, "expectedVersion": null }</example>
    public required SetTaxPayAmountInput Pay { get; init; }
}
