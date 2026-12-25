using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SetTournamentSideCuts;

internal sealed class SetTournamentSideCutsCommandHandler(AppDbContext appDbContext)
    : ICommandHandler<SetTournamentSideCutsCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SetTournamentSideCutsCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .Include(t => t.SideCuts)
            .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        var activeIds = await appDbContext.SideCuts
            .Where(sideCut => sideCut.Active)
            .Select(sideCut => sideCut.Id)
            .ToListAsync(cancellationToken);

        if (command.SideCuts.Any(setting => !activeIds.Contains(setting.SideCutId)))
        {
            return TournamentErrors.SideCutUnknown;
        }

        var result = tournament.SetSideCuts(command.SideCuts);
        if (result.IsError)
        {
            return result.Errors;
        }

        await appDbContext.SaveChangesAsync(cancellationToken);

        return Result.Updated;
    }
}
