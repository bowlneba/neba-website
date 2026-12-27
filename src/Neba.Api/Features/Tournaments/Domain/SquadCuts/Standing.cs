namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

internal sealed record Standing(
    Ulid CompetitorId,
    IReadOnlyList<GameScore> Games,
    bool Advances,
    SquadId? AdvancedInSquadId)
{
    public int Total => Games.Sum(game => game.Score);
}
