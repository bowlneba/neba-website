using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListOutstandingFines;

internal sealed class ListOutstandingFinesQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListOutstandingFinesQuery, ErrorOr<IReadOnlyCollection<BowlerFineDto>>>
{
    public async Task<ErrorOr<IReadOnlyCollection<BowlerFineDto>>> HandleAsync(
        ListOutstandingFinesQuery query, CancellationToken cancellationToken)
    {
        // Squad.Tournament is not a mapped navigation, so go through the tournament's squads.
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.TournamentId)
            .Select(tournament => new { tournament.EndDate, SquadIds = tournament.Squads.Select(squad => squad.Id).ToList() })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return BowlerFineErrors.TournamentNotFound(query.TournamentId);
        }

        IReadOnlyCollection<BowlerFineDto> fines = await appDbContext.BowlerFines
            .AsNoTracking()
            .Where(fine => fine.Status == FineStatus.Unpaid
                // A fine from a later tournament can never be paid at this one: no date fits both.
                && fine.GivenTournament.StartDate <= tournament.EndDate
                && appDbContext.Registrations.Any(registration =>
                    registration.BowlerId == fine.BowlerId && tournament.SquadIds.Contains(registration.SquadId)))
            .InListOrder()
            .SelectDto()
            .ToListAsync(cancellationToken);

        return fines.ToErrorOr();
    }
}