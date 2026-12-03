namespace Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

/// <summary>Saves a bowler's address.</summary>
public sealed record SaveBowlerAddressRequest
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The address to save.</summary>
    public required SaveBowlerAddressInput Address { get; init; }
}
