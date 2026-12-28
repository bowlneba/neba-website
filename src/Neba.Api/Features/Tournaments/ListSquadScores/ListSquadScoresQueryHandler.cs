using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSquadScores;

internal sealed class ListSquadScoresQueryHandler(SquadStandingsReader reader)
    : IQueryHandler<ListSquadScoresQuery, ErrorOr<SquadScoresDto>>
{
    public async Task<ErrorOr<SquadScoresDto>> HandleAsync(
        ListSquadScoresQuery query, CancellationToken cancellationToken)
    {
        var reading = await reader.ReadAsync(query.Id, cancellationToken);

        return reading.IsError
            ? reading.Errors
            : new SquadScoresDto { Squads = reading.Value.Squads };
    }
}
