namespace Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

/// <summary>Marks a year's pay complete.</summary>
public sealed record MarkTaxPayCompleteRequest
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The acknowledgement.</summary>
    /// <example>{ "acknowledgeWarnings": false }</example>
    public required MarkTaxPayCompleteInput Completion { get; init; }
}
