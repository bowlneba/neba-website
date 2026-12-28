namespace Neba.Website.Server.Tournaments.Detail.Scores;

/// <summary>One squad's scores, ready to show.</summary>
public sealed record SquadSheetViewModel
{
    /// <summary>The squad's ID.</summary>
    public required string Id { get; init; }
    /// <summary>The day and time, such as Sat 9 AM.</summary>
    public required string Label { get; init; }
    /// <summary>The line above the list.</summary>
    public required SquadSummaryViewModel Summary { get; init; }
    /// <summary>The total needed to advance; null with no cut.</summary>
    public required int? CutScore { get; init; }
    /// <summary>Games shown for each bowler.</summary>
    public required int GameCount { get; init; }
    /// <summary>Bowlers with every game, in standings order.</summary>
    public required IReadOnlyList<ScoreRowViewModel> Finished { get; init; }
    /// <summary>Bowlers short of games.</summary>
    public required IReadOnlyList<ScoreRowViewModel> DidNotFinish { get; init; }

    /// <summary>The cut line goes after this row of <see cref="Finished"/>; -1 for no line.</summary>
    public required int CutAfter { get; init; }

    /// <summary>Whether no bowler has every game yet, so there is no cut.</summary>
    public bool IsPartlyImported { get; init; }

    /// <summary>Whether anyone is listed.</summary>
    public bool HasScores => Finished.Count > 0 || DidNotFinish.Count > 0;
}
