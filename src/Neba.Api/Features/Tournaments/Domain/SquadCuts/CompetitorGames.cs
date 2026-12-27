namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

/// <summary>One competitor's games in a squad. The id is a bowler's here, and can be a team's later.</summary>
internal sealed record CompetitorGames(Ulid CompetitorId, IReadOnlyList<GameScore> Games);
