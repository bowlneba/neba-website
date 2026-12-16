namespace Neba.Api.Contracts.TaxReporting.FileTaxReturns;

/// <summary>Sends the drafts of a form and year. Cannot be undone.</summary>
public sealed record FileTaxReturnsRequest
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The form.</summary>
    /// <example>1099-misc</example>
    public required string Form { get; init; }

    /// <summary>What staff confirmed.</summary>
    /// <example>{ "expectedCount": 30 }</example>
    public required FileTaxReturnsInput Transmission { get; init; }
}
