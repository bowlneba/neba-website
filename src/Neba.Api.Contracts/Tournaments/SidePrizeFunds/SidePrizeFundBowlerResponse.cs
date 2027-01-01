namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>A bowler with a result.</summary>
public sealed record SidePrizeFundBowlerResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01JSTX1234567890ABCDEFGH4N</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Dana Ruiz</example>
    public required string Name { get; init; }

    /// <summary>Their place in the tournament.</summary>
    /// <example>12</example>
    public required int ResultPlace { get; init; }

    /// <summary>Whether their money may go to SMART.</summary>
    /// <example>true</example>
    public required bool MayTakeScholarship { get; init; }

    /// <summary>Whether the SMART box starts ticked: under 18 on the end date.</summary>
    /// <example>true</example>
    public required bool StartsAsScholarship { get; init; }
}
