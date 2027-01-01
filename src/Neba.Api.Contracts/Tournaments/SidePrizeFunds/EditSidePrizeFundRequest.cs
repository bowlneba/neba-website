namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>Changes a side prize fund.</summary>
public sealed record EditSidePrizeFundRequest
{
    /// <summary>The tournament, from the route.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string TournamentId { get; init; }

    /// <summary>The fund, from the route.</summary>
    /// <example>01JSTX1234567890ABCDEFGH2K</example>
    public required string FundId { get; init; }

    /// <summary>The fund.</summary>
    public required SidePrizeFundInput Fund { get; init; }
}
