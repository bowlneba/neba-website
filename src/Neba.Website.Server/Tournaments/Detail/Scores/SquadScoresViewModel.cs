namespace Neba.Website.Server.Tournaments.Detail.Scores;

/// <summary>A tournament's squad scores, ready to show.</summary>
public sealed record SquadScoresViewModel(IReadOnlyList<SquadSheetViewModel> Squads)
{
    /// <summary>Whether any squad has scores.</summary>
    public bool HasScores => Squads.Any(squad => squad.HasScores);
}