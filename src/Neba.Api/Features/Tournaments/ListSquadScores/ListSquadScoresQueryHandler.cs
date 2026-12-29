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
            : new SquadScoresDto { Squads = [.. reading.Value.Squads.Select(WithoutUnscored)] };
    }

    // Paid bowlers with no scores are for staff only: next to the public lane list, naming them shows who has not paid.
    // The entry count still includes them.
    private static SquadStandingsDto WithoutUnscored(SquadStandingsDto squad)
        => squad with
        {
            // A partly imported squad lists them as finished, so both lists need the filter.
            Finished = [.. squad.Finished.Where(HasScore)],
            DidNotFinish = [.. squad.DidNotFinish.Where(HasScore)]
        };

    private static bool HasScore(SquadScoreRowDto row)
        => row.Games.Any(game => game is not null);
}