using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.ListTinDifferences;

/// <summary>A bowler whose Software record differs from what the website holds.</summary>
public sealed record TinDifferenceResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Pell, Marcus</example>
    public required string BowlerName { get; init; }

    /// <summary>The TIN status.</summary>
    /// <example>verified</example>
    [PrivateData]
    public required string Status { get; init; }

    /// <summary>The fields that differ.</summary>
    /// <example>["lastName"]</example>
    public required IReadOnlyCollection<string> Fields { get; init; }
}
