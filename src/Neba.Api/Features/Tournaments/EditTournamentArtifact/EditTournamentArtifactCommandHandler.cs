using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.EditTournamentArtifact;

internal sealed class EditTournamentArtifactCommandHandler(AppDbContext appDbContext, IFusionCache cache)
    : ICommandHandler<EditTournamentArtifactCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(EditTournamentArtifactCommand command, CancellationToken cancellationToken)
    {
        var artifact = await appDbContext.TournamentArtifacts
            .SingleOrDefaultAsync(
                a => a.Id == command.ArtifactId && a.TournamentId == command.TournamentId, cancellationToken);

        if (artifact is null)
        {
            return TournamentArtifactErrors.NotFound(command.ArtifactId);
        }

        var squadIds = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == command.TournamentId)
            .SelectMany(t => t.Squads.Select(squad => squad.Id))
            .ToListAsync(cancellationToken);

        var updated = artifact.Update(command.Details, squadIds);

        if (updated.IsError)
        {
            return updated.Errors;
        }

        await appDbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{command.TournamentId}", token: cancellationToken);

        return Result.Updated;
    }
}
