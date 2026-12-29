using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.AddTournamentArtifact;

internal sealed class AddTournamentArtifactCommandHandler(AppDbContext appDbContext, IFusionCache cache, TimeProvider timeProvider)
    : ICommandHandler<AddTournamentArtifactCommand, TournamentArtifactId>
{
    public async Task<ErrorOr<TournamentArtifactId>> HandleAsync(
        AddTournamentArtifactCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == command.TournamentId)
            .Select(t => new { SquadIds = t.Squads.Select(squad => squad.Id).ToList() })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentArtifactErrors.TournamentNotFound(command.TournamentId);
        }

        if (!TournamentArtifactFiles.IsArtifactUpload(command.File))
        {
            return TournamentArtifactErrors.FileNotUploaded;
        }

        var claim = await StoredFileClaim.EnsureClaimableAsync(
            appDbContext, command.File, current: null, TournamentArtifactErrors.FileNotUploaded, cancellationToken);

        if (claim.IsError)
        {
            return claim.Errors;
        }

        var artifact = TournamentArtifact.Create(
            command.TournamentId, command.Details, command.File, tournament.SquadIds, command.AddedBy, timeProvider.GetUtcNow());

        if (artifact.IsError)
        {
            return artifact.Errors;
        }

        appDbContext.TournamentArtifacts.Add(artifact.Value);
        await PendingUploadCleaner.RemoveClaimedAsync(appDbContext, command.File, cancellationToken);
        await appDbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{command.TournamentId}", token: cancellationToken);

        return artifact.Value.Id;
    }
}
