namespace Neba.Api.Contracts.TaxReporting.GetTaxReturnCounts;

/// <summary>Returns that need attention.</summary>
public sealed record TaxReturnCountsResponse
{
    /// <summary>Rejected by the IRS.</summary>
    /// <example>0</example>
    public required int RejectedCount { get; init; }

    /// <summary>Refused by TaxBandits.</summary>
    /// <example>1</example>
    public required int ErrorCount { get; init; }

    /// <summary>Earnings changed after filing.</summary>
    /// <example>0</example>
    public required int ChangedCount { get; init; }
}
