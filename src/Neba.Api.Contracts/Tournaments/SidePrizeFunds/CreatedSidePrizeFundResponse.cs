namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>The new fund.</summary>
public sealed record CreatedSidePrizeFundResponse
{
    /// <summary>The fund's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGH2K</example>
    public required string Id { get; init; }
}
