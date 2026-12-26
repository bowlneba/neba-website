using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

internal sealed class GetTournamentSideCutsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetTournamentSideCutsQuery, ErrorOr<TournamentSideCutsDto>>
{
    public async Task<ErrorOr<TournamentSideCutsDto>> HandleAsync(
        GetTournamentSideCutsQuery query, CancellationToken cancellationToken)
    {
        var found = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.TournamentId)
            .Select(tournament => new
            {
                SideCuts = tournament.SideCuts
                    .Select(sideCut => new TournamentSideCutDto
                    {
                        SideCutId = sideCut.SideCutId,
                        Name = sideCut.SideCut.Name,
                        Priority = sideCut.Priority,
                        Ratio = sideCut.Ratio
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return found is null
            ? TournamentErrors.TournamentNotFound(query.TournamentId)
            : new TournamentSideCutsDto { SideCuts = found.SideCuts };
    }
}