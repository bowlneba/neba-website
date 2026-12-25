using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Fines;

/// <summary>What staff enter when they let a bowler off a fine.</summary>
public sealed record FineWaiverInput
{
    /// <summary>Why the bowler is let off.</summary>
    /// <example>First time.</example>
    [PrivateData]
    public required string Reason { get; init; }
}