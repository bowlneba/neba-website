namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>One winner.</summary>
public sealed record SidePrizeFundWinnerResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01JSTX1234567890ABCDEFGH4N</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Dana Ruiz</example>
    public required string Name { get; init; }

    /// <summary>The place, from 1.</summary>
    /// <example>1</example>
    public required int Place { get; init; }

    /// <summary>The money.</summary>
    /// <example>500</example>
    public required decimal Amount { get; init; }

    /// <summary>Whether the money goes to SMART.</summary>
    /// <example>true</example>
    public required bool IsScholarship { get; init; }

    /// <summary>False for a saved winner who no longer qualifies.</summary>
    /// <example>true</example>
    public required bool IsEligible { get; init; }
}
