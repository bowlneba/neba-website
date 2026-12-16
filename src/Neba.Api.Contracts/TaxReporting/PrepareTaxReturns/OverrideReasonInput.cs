using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;

/// <summary>Why a bowler is filed without a verified location.</summary>
public sealed record OverrideReasonInput
{
    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>Why.</summary>
    /// <example>Confirmed by phone.</example>
    [PrivateData]
    public required string Reason { get; init; }
}
