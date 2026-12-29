using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One game's score for a match competitor.</summary>
public sealed class MatchGameScore
{
    /// <summary>Game within the match, from 1.</summary>
    public required short GameNumber { get; init; }
    /// <summary>Who bowled it; null for a Baker game.</summary>
    public BowlerId? BowlerId { get; init; }
    /// <summary>Pins, 0 to 300.</summary>
    public required int Score { get; init; }

    internal static ErrorOr<MatchGameScore> Create(short gameNumber, BowlerId? bowlerId, int score)
        => gameNumber < 1 || score is < 0 or > 300
            ? MatchPlayErrors.GameScoreInvalid(gameNumber, score)
            : new MatchGameScore { GameNumber = gameNumber, BowlerId = bowlerId, Score = score };
}