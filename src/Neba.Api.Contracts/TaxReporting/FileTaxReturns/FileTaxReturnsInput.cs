namespace Neba.Api.Contracts.TaxReporting.FileTaxReturns;

/// <summary>What staff confirmed.</summary>
public sealed record FileTaxReturnsInput
{
    /// <summary>The number of drafts staff typed.</summary>
    /// <example>30</example>
    public required int ExpectedCount { get; init; }
}
