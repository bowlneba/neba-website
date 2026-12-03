namespace Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;

/// <summary>How many living bowlers each address filter holds.</summary>
public sealed record BowlerAddressCountsResponse
{
    /// <summary>Not verified.</summary>
    /// <example>120</example>
    public required int Unverified { get; init; }

    /// <summary>No address.</summary>
    /// <example>40</example>
    public required int NoAddress { get; init; }

    /// <summary>Marked as impossible to verify.</summary>
    /// <example>3</example>
    public required int CannotBeVerified { get; init; }

    /// <summary>Not sent to the management software.</summary>
    /// <example>2</example>
    public required int NotSent { get; init; }

    /// <summary>Verified.</summary>
    /// <example>2500</example>
    public required int Verified { get; init; }

    /// <summary>Every living bowler.</summary>
    /// <example>2663</example>
    public required int All { get; init; }
}
