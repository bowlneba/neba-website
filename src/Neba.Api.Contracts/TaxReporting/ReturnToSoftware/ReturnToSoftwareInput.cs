using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.ReturnToSoftware;

/// <summary>The new owner and why.</summary>
public sealed record ReturnToSoftwareInput
{
    /// <summary>Always Software.</summary>
    /// <example>Software</example>
    public required string Owner { get; init; }

    /// <summary>Why.</summary>
    /// <example>Checked against a signed W-9.</example>
    [PrivateData]
    public required string Reason { get; init; }

    /// <summary>The version read, so an old read is refused.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}
