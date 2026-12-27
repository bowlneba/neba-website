using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSquadScores;

/// <summary>
/// Not an <c>ICachedQuery</c> on purpose: each copy of the API keeps its own memory cache, and an import must show at
/// the next load.
/// </summary>
internal sealed record ListSquadScoresQuery
    : IQuery<ErrorOr<SquadScoresDto>>
{
    public required TournamentId Id { get; init; }
}