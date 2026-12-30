using Neba.Api.Features.Bowlers.Domain;
namespace Neba.Api.Features.Tournaments.Domain;

internal sealed record MatchPlayDefinition(
    IReadOnlyList<TournamentFinalistDefinition> Finalists, IReadOnlyList<MatchDefinition> Matches)
{
    public static MatchPlayDefinition Empty { get; } = new([], []);
}

internal sealed record TournamentFinalistDefinition(BowlerId BowlerId, int? Seed);

internal sealed record MatchDefinition(
    MatchBracketSide? BracketSide, short Round, short MatchNumber, short AdvancingCount,
    IReadOnlyList<MatchCompetitorDefinition> Competitors);

internal sealed record MatchCompetitorDefinition(
    BowlerId BowlerId, bool Won, bool Forfeited, string? ForfeitReason, IReadOnlyList<MatchGameScoreDefinition> Scores,
    int? TieBreakerScore = null);

internal sealed record MatchGameScoreDefinition(short GameNumber, BowlerId? BowlerId, int Score);