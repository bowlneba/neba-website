using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Messaging;
using Neba.Api.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.DeleteTournamentArtifact;

internal sealed class DeleteTournamentArtifactCommandHandler(
    AppDbContext appDbContext,
    IBackgroundJobScheduler backgroundJobScheduler,
    IFusionCache cache)
    : ICommandHandler<DeleteTournamentArtifactCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(DeleteTournamentArtifactCommand command, CancellationToken cancellationToken)
    {
        var artifact = await appDbContext.TournamentArtifacts
            .SingleOrDefaultAsync(
                a => a.Id == command.ArtifactId && a.TournamentId == command.TournamentId, cancellationToken);

        if (artifact is null)
        {
            return Result.Deleted;
        }

        appDbContext.TournamentArtifacts.Remove(artifact);
        await appDbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{command.TournamentId}", token: cancellationToken);

        backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
        {
            Files = [new BlobReference { Container = artifact.File.Container, Path = artifact.File.Path }]
        });

        return Result.Deleted;
    }
}
