using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed record PrintSquadScoresQuery : IQuery<ErrorOr<SquadScoreSheetFileDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required SquadId SquadId { get; init; }
}
