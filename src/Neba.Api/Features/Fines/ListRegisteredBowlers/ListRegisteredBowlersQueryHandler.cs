using ErrorOr;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListRegisteredBowlers;

internal sealed class ListRegisteredBowlersQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListRegisteredBowlersQuery, ErrorOr<IReadOnlyCollection<RegisteredBowlerDto>>>
{
    public async Task<ErrorOr<IReadOnlyCollection<RegisteredBowlerDto>>> HandleAsync(
        ListRegisteredBowlersQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.TournamentId)
            .Select(tournament => new { SquadIds = tournament.Squads.Select(squad => squad.Id).ToList() })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return BowlerFineErrors.TournamentNotFound(query.TournamentId);
        }

        IReadOnlyCollection<RegisteredBowlerDto> bowlers = await appDbContext.Bowlers
            .AsNoTracking()
            // Deceased bowlers cannot be picked (docs/learnings/backend.md, "Deceased bowlers").
            .Where(bowler => !bowler.IsDeceased
                && appDbContext.Registrations.Any(registration =>
                    registration.BowlerId == bowler.Id && tournament.SquadIds.Contains(registration.SquadId)))
            .OrderBy(bowler => bowler.Name.LastName)
            .ThenBy(bowler => bowler.Name.FirstName)
            .Select(bowler => new RegisteredBowlerDto { Id = bowler.Id, Name = bowler.Name, UsbcId = bowler.UsbcId })
            .ToListAsync(cancellationToken);

        return bowlers.ToErrorOr();
    }
}
