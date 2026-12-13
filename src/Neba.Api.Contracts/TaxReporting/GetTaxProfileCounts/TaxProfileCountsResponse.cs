namespace Neba.Api.Contracts.TaxReporting.GetTaxProfileCounts;

/// <summary>Counts for the portal Home.</summary>
public sealed record TaxProfileCountsResponse
{
    /// <summary>Bowlers whose Software record differs.</summary>
    /// <example>2</example>
    public required int DiffersFromSoftwareCount { get; init; }
}
