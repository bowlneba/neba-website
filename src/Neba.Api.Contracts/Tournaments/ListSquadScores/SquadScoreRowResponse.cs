namespace Neba.Api.Contracts.Tournaments.ListSquadScores;

/// <summary>One bowler's scores in a squad.</summary>
public sealed record SquadScoreRowResponse
{
    /// <summary>The bowler's display name.</summary>
    /// <example>Jane Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>The letters of the side cut the bowler is in; null for none.</summary>
    /// <example>SS</example>
    public string? SideCutAbbreviation { get; init; }

    /// <summary>That side cut's name.</summary>
    /// <example>Super Senior</example>
    public string? SideCutName { get; init; }

    /// <summary>That side cut's color, as hex.</summary>
    /// <example>#FBF592</example>
    public string? SideCutColor { get; init; }

    /// <summary>Scores in game order; index 0 is game 1, and null is a game with no score.</summary>
    /// <example>[220,230,210,225,215]</example>
    public required IReadOnlyList<int?> Games { get; init; }

    /// <summary>The total of the games bowled.</summary>
    /// <example>1100</example>
    public required int Total { get; init; }

    /// <summary>Whether the bowler advances through this squad's cut.</summary>
    /// <example>true</example>
    public required bool Advances { get; init; }

    /// <summary>The earlier squad the bowler advanced from, if any.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Y</example>
    public string? AdvancedInSquadId { get; init; }

    /// <summary>Pins over or under 200 a game; null with no scores.</summary>
    /// <example>100</example>
    public int? OverUnder { get; init; }

    /// <summary>Game numbers where this is the squad's high game.</summary>
    /// <example>[1,3]</example>
    public required IReadOnlyList<int> HighGames { get; init; }

    /// <summary>Game numbers in a full block of 800 or more.</summary>
    /// <example>[1,2,3]</example>
    public required IReadOnlyList<int> BigBlockGames { get; init; }
}
