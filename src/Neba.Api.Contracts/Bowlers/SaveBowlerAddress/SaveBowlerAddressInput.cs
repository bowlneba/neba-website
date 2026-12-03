using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

/// <summary>A picked match or a typed address. Exactly one of <see cref="MatchToken"/> and <see cref="Typed"/>.</summary>
public sealed record SaveBowlerAddressInput
{
    /// <summary>The version read with the address.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }

    /// <summary>Unit, saved with either kind of address.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>Marks a typed address as impossible to verify.</summary>
    /// <example>false</example>
    public bool CannotBeVerified { get; init; }

    /// <summary>The token of the picked match.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public string? MatchToken { get; init; }

    /// <summary>The address as typed, saved unverified.</summary>
    public TypedAddressInput? Typed { get; init; }
}
