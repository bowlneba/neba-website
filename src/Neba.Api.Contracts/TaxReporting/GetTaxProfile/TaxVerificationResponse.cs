using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetTaxProfile;

/// <summary>Who verified the name and SSN, and when.</summary>
public sealed record TaxVerificationResponse
{
    /// <summary>When the pair was verified.</summary>
    /// <example>2026-12-01T12:00:00+00:00</example>
    public required DateTimeOffset AtUtc { get; init; }

    /// <summary>Who verified it.</summary>
    /// <example>TaxBandits</example>
    [PersonalData]
    public required string ByName { get; init; }

    /// <summary>Why staff verified it by hand; null after a match.</summary>
    /// <example>Checked against a signed W-9.</example>
    [PrivateData]
    public string? Reason { get; init; }
}
