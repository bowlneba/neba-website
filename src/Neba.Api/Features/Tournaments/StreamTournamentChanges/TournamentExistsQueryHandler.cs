using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class TournamentExistsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<TournamentExistsQuery, bool>
{
    public Task<bool> HandleAsync(TournamentExistsQuery query, CancellationToken cancellationToken)
        => appDbContext.Tournaments
            .AsNoTracking()
            .AnyAsync(tournament => tournament.Id == query.Id, cancellationToken);
}
