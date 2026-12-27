namespace Neba.Website.Server.Tournaments.Detail.Scores;

/// <summary>One bowler's row.</summary>
public sealed record ScoreRowViewModel
{
    /// <summary>The bowler's display name.</summary>
    public required string BowlerName { get; init; }
    /// <summary>The side cut the bowler is in, if any.</summary>
    public required SideCutBadge? Badge { get; init; }
    /// <summary>Pins over or under 200 a game, such as +250; empty with no scores.</summary>
    public required string OverUnder { get; init; }
    /// <summary>The class that colors the +/-.</summary>
    public required string OverUnderCss { get; init; }
    /// <summary>One cell for each game of the squad.</summary>
    public required IReadOnlyList<ScoreCellViewModel> Games { get; init; }
    /// <summary>The total; null with no scores.</summary>
    public required int? Total { get; init; }
    /// <summary>Says which earlier squad the bowler advanced from.</summary>
    public required string? AdvancedOn { get; init; }
}