using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.VerifyTinManually;

/// <summary>Why the pair is verified.</summary>
public sealed record VerifyTinManuallyInput
{
    /// <summary>Why.</summary>
    /// <example>Checked against a signed W-9.</example>
    [PrivateData]
    public required string Reason { get; init; }

    /// <summary>The version read, so an old read is refused.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}
