using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.CheckTin;

/// <summary>Where a bowler stands after a check was sent.</summary>
public sealed record TinCheckResponse
{
    /// <summary>The TIN status.</summary>
    /// <example>pending</example>
    [PrivateData]
    public required string Status { get; init; }

    /// <summary>Checks left for this SSN.</summary>
    /// <example>2</example>
    public required int TriesLeft { get; init; }

    /// <summary>When another check is allowed, when none is left.</summary>
    /// <example>2026-12-05T12:00:00+00:00</example>
    public DateTimeOffset? CanTryAgainAtUtc { get; init; }
}
