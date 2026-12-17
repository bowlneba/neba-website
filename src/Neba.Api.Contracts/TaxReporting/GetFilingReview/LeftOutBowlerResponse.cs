using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>A bowler left out of filing.</summary>
public sealed record LeftOutBowlerResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000002</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Jones, Lee</example>
    public required string BowlerName { get; init; }

    /// <summary>What they earned.</summary>
    /// <example>2500.00</example>
    [PrivateData]
    public required decimal TotalAmount { get; init; }

    /// <summary>Why they are left out.</summary>
    /// <example>["outsideUnitedStates"]</example>
    public required IReadOnlyCollection<string> LeftOutReasons { get; init; }
}