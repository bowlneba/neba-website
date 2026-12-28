using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetSquadScores;

internal sealed class GetSquadScoresQueryHandler(SquadStandingsReader reader)
    : IQueryHandler<GetSquadScoresQuery, ErrorOr<GetSquadScoresDto>>
{
    public async Task<ErrorOr<GetSquadScoresDto>> HandleAsync(
        GetSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var reading = await reader.ReadAsync(query.TournamentId, cancellationToken);

        if (reading.IsError)
        {
            return reading.Errors;
        }

        return reading.Value.SquadIds.Contains(query.SquadId)
            ? new GetSquadScoresDto
            {
                Standings = reading.Value.Squads.SingleOrDefault(s => s.SquadId == query.SquadId)
            }
            : TournamentErrors.SquadNotFound(query.SquadId);
    }
}