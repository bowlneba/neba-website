namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>One sponsor's money.</summary>
public sealed record SidePrizeFundContributionResponse
{
    /// <summary>The sponsor.</summary>
    /// <example>01JSTX1234567890ABCDEFGH3M</example>
    public required string SponsorId { get; init; }

    /// <summary>The sponsor's name.</summary>
    /// <example>Acme Lanes</example>
    public required string SponsorName { get; init; }

    /// <summary>The money.</summary>
    /// <example>500</example>
    public required decimal Amount { get; init; }
}
