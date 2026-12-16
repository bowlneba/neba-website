namespace Neba.Api.Contracts.TaxReporting.FileTaxReturns;

/// <summary>The queued send.</summary>
public sealed record FileTaxReturnsResponse
{
    /// <summary>The filing to watch.</summary>
    /// <example>01000000000000000000000005</example>
    public required string FilingId { get; init; }
}
