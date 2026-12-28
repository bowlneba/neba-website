using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetSquadScores;

internal sealed record GetSquadScoresQuery : IQuery<ErrorOr<GetSquadScoresDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required SquadId SquadId { get; init; }
}
