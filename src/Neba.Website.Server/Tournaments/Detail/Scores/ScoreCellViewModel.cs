namespace Neba.Website.Server.Tournaments.Detail.Scores;

/// <summary>One game and how to mark it.</summary>
public sealed record ScoreCellViewModel(int? Score, bool IsSquadHigh, bool IsPerfect, bool InBigBlock);