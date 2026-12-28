using ErrorOr;
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The finalists compared with each other in one round.</summary>
public sealed class Match
{
    private readonly List<MatchCompetitor> _competitors = [];

    /// <summary>Unique identifier.</summary>
    public required MatchId Id { get; init; }
    /// <summary>Double elimination side; otherwise null.</summary>
    public MatchBracketSide? BracketSide { get; init; }
    /// <summary>Competitors left, or the ordinal within a Masters side.</summary>
    public required short Round { get; init; }
    /// <summary>Position within the round, from 1.</summary>
    public required short MatchNumber { get; init; }
    /// <summary>How many competitors advance.</summary>
    public required short AdvancingCount { get; init; }
    /// <summary>The competitors.</summary>
    public IReadOnlyCollection<MatchCompetitor> Competitors => _competitors.AsReadOnly();

    internal static ErrorOr<Match> Create(MatchBracketSide? bracketSide, short round, short matchNumber, short advancingCount)
        => round < 1 || matchNumber < 1 || advancingCount < 1
            ? MatchPlayErrors.MatchNumbersInvalid(round, matchNumber)
            : new Match
            {
                Id = MatchId.New(),
                BracketSide = bracketSide,
                Round = round,
                MatchNumber = matchNumber,
                AdvancingCount = advancingCount
            };

    internal ErrorOr<Success> AddCompetitor(MatchCompetitor competitor)
    {
        if (_competitors.Exists(c => c.TournamentFinalistId == competitor.TournamentFinalistId))
        {
            return MatchPlayErrors.CompetitorDuplicated(Round, MatchNumber);
        }

        _competitors.Add(competitor);
        return Result.Success;
    }

    internal void RemoveCompetitor(MatchCompetitor competitor) => _competitors.Remove(competitor);
}
