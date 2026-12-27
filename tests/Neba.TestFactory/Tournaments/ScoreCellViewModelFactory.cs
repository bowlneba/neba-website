using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.TestFactory.Tournaments;

public static class ScoreCellViewModelFactory
{
    public const int ValidScore = 200;

    public static ScoreCellViewModel Create(
        int? score = null,
        bool isSquadHigh = false,
        bool isPerfect = false,
        bool inBigBlock = false)
        => new(score ?? ValidScore, isSquadHigh, isPerfect, inBigBlock);

    /// <summary>A game with no score.</summary>
    public static ScoreCellViewModel Empty()
        => new(null, false, false, false);
}
