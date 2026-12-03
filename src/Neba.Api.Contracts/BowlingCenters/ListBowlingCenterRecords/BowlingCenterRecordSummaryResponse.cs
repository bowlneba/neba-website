using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;

/// <summary>One bowling center on the staff list.</summary>
public sealed record BowlingCenterRecordSummaryResponse
{
    /// <summary>The certification number. A value starting with x is an internal placeholder; do not show it.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>Name.</summary>
    /// <example>Example Lanes</example>
    public required string Name { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    public required string City { get; init; }

    /// <summary>State code.</summary>
    /// <example>MA</example>
    [OpenApiSmartEnum("UsState")]
    public required string Region { get; init; }

    /// <summary>Status name.</summary>
    /// <example>Open</example>
    [OpenApiSmartEnum("BowlingCenterStatus")]
    public required string Status { get; init; }
}
