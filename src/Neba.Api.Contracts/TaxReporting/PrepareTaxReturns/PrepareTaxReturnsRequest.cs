namespace Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;

/// <summary>Prepares drafts for a form and year.</summary>
public sealed record PrepareTaxReturnsRequest
{
    /// <summary>The tax year.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The form.</summary>
    /// <example>1099-misc</example>
    public required string Form { get; init; }

    /// <summary>What staff entered.</summary>
    /// <example>{ "overrideReasons": [] }</example>
    public required PrepareTaxReturnsInput Preparation { get; init; }
}
