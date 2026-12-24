using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSquads;

internal sealed class ListSquadsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListSquadsQuery, ErrorOr<IReadOnlyCollection<SquadDto>>>
{
    public async Task<ErrorOr<IReadOnlyCollection<SquadDto>>> HandleAsync(
        ListSquadsQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.Id)
            .Select(tournament => new
            {
                Squads = tournament.Squads.Select(squad => new { squad.Id, squad.BowlingDateTimeUtc }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.Id);
        }

        IReadOnlyCollection<SquadDto> squads =
        [
            .. tournament.Squads
                .OrderBy(squad => squad.BowlingDateTimeUtc)
                .Select(squad => new SquadDto
                {
                    Id = squad.Id,
                    StartsAt = TimeZoneInfo.ConvertTime(squad.BowlingDateTimeUtc, EasternTimeZone.Instance)
                })
        ];

        return squads.ToErrorOr();
    }
}
