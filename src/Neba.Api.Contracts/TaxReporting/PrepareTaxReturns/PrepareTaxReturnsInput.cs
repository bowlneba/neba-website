namespace Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;

/// <summary>What staff entered before preparing.</summary>
public sealed record PrepareTaxReturnsInput
{
    /// <summary>One reason for each bowler whose mail is not verified.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<OverrideReasonInput> OverrideReasons { get; init; }
}
