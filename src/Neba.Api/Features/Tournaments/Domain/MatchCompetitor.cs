using ErrorOr;

using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A finalist's part in a match.</summary>
public sealed class MatchCompetitor
{
    /// <summary>Longest forfeit reason.</summary>
    public const int ForfeitReasonMaxLength = 200;
    private readonly List<MatchGameScore> _scores = [];

    /// <summary>The finalist.</summary>
    public required TournamentFinalistId TournamentFinalistId { get; init; }
    /// <summary>Whether the finalist advanced.</summary>
    public bool Won { get; init; }
    /// <summary>Whether the finalist forfeited.</summary>
    public bool Forfeited { get; init; }
    /// <summary>Why; only on a forfeit.</summary>
    [PrivateData]
    public string? ForfeitReason { get; init; }
    /// <summary>Pins bowled in the roll-off, all rounds added; null without a roll-off.</summary>
    public int? TieBreakerScore { get; init; }
    /// <summary>Game scores; empty when none was recorded.</summary>
    public IReadOnlyCollection<MatchGameScore> Scores => _scores.AsReadOnly();

    internal static ErrorOr<MatchCompetitor> Create(
        TournamentFinalistId finalistId, bool won, bool forfeited, string? forfeitReason,
        IReadOnlyCollection<MatchGameScoreDefinition> scores, int? tieBreakerScore = null)
    {
        if (won && forfeited)
        {
            return MatchPlayErrors.WonAndForfeited;
        }

        if (forfeitReason is not null
            && (!forfeited || string.IsNullOrWhiteSpace(forfeitReason) || forfeitReason.Length > ForfeitReasonMaxLength))
        {
            return MatchPlayErrors.ForfeitReasonInvalid;
        }

        if (scores.Select(s => s.GameNumber).Distinct().Count() != scores.Count)
        {
            return MatchPlayErrors.GameDuplicated;
        }

        if (tieBreakerScore < 0)
        {
            return MatchPlayErrors.TieBreakerScoreInvalid;
        }

        var competitor = new MatchCompetitor
        {
            TournamentFinalistId = finalistId,
            Won = won,
            Forfeited = forfeited,
            ForfeitReason = forfeitReason,
            TieBreakerScore = tieBreakerScore
        };

        foreach (var score in scores)
        {
            var created = MatchGameScore.Create(score.GameNumber, score.BowlerId, score.Score);
            if (created.IsError)
            {
                return created.Errors;
            }

            competitor._scores.Add(created.Value);
        }

        return competitor;
    }
}