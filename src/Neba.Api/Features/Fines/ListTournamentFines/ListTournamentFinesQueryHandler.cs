using ErrorOr;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListTournamentFines;

internal sealed class ListTournamentFinesQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListTournamentFinesQuery, ErrorOr<IReadOnlyCollection<BowlerFineDto>>>
{
    public async Task<ErrorOr<IReadOnlyCollection<BowlerFineDto>>> HandleAsync(
        ListTournamentFinesQuery query, CancellationToken cancellationToken)
    {
        if (!await appDbContext.Tournaments.AnyAsync(tournament => tournament.Id == query.TournamentId, cancellationToken))
        {
            return BowlerFineErrors.TournamentNotFound(query.TournamentId);
        }

        IReadOnlyCollection<BowlerFineDto> fines = await appDbContext.BowlerFines
            .AsNoTracking()
            .Where(fine => fine.GivenTournamentId == query.TournamentId || fine.PaidTournamentId == query.TournamentId)
            .InListOrder()
            .SelectDto()
            .ToListAsync(cancellationToken);

        return fines.ToErrorOr();
    }
}
