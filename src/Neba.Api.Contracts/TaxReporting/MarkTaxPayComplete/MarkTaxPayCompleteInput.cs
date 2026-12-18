namespace Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

/// <summary>What staff confirmed.</summary>
public sealed record MarkTaxPayCompleteInput
{
    /// <summary>Whether staff accepted that the count is not final or an amount is marked.</summary>
    /// <example>false</example>
    public bool AcknowledgeWarnings { get; init; }
}
