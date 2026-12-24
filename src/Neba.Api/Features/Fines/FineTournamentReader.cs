using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Fines;

internal static class FineTournamentReader
{
    extension(AppDbContext appDbContext)
    {
        /// <summary>What a fine needs to know about a tournament; null when there is none.</summary>
        public Task<FineTournamentFacts?> ReadFineTournamentAsync(TournamentId id, CancellationToken cancellationToken)
            => appDbContext.Tournaments
                .AsNoTracking()
                .Where(tournament => tournament.Id == id)
                .Select(tournament => new FineTournamentFacts
                {
                    Id = tournament.Id,
                    Status = tournament.Status,
                    StartDate = tournament.StartDate,
                    EndDate = tournament.EndDate,
                    SquadIds = tournament.Squads.Select(squad => squad.Id).ToList()
                })
                .SingleOrDefaultAsync(cancellationToken);
    }
}
