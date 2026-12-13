using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetTaxProfile;

/// <summary>An action staff took on the record.</summary>
public sealed record TaxHistoryResponse
{
    /// <summary>What was done.</summary>
    /// <example>manuallyVerified</example>
    public required string Action { get; init; }

    /// <summary>Why.</summary>
    /// <example>Checked against a signed W-9.</example>
    [PrivateData]
    public required string Reason { get; init; }

    /// <summary>Who did it.</summary>
    /// <example>staff@example.com</example>
    [PersonalData]
    public required string ByName { get; init; }

    /// <summary>When.</summary>
    /// <example>2026-12-01T12:00:00+00:00</example>
    public required DateTimeOffset AtUtc { get; init; }
}
