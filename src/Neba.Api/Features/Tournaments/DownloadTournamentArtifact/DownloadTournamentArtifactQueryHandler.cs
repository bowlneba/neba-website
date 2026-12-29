using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Storage;

namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed class DownloadTournamentArtifactQueryHandler(AppDbContext appDbContext, IFileStorageService fileStorageService)
    : IQueryHandler<DownloadTournamentArtifactQuery, ErrorOr<TournamentArtifactFileDto>>
{
    public async Task<ErrorOr<TournamentArtifactFileDto>> HandleAsync(
        DownloadTournamentArtifactQuery query, CancellationToken cancellationToken)
    {
        var artifact = await appDbContext.TournamentArtifacts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                a => a.Id == query.ArtifactId && a.TournamentId == query.TournamentId, cancellationToken);

        // A staff-only file answers as a missing one does.
        if (artifact is null || (!query.IncludeStaffOnly && artifact.Audience != ArtifactAudience.Public))
        {
            return TournamentArtifactErrors.NotFound(query.ArtifactId);
        }

        var blob = await fileStorageService.OpenReadAsync(artifact.File.Container, artifact.File.Path, cancellationToken);

        return blob is null
            ? TournamentArtifactErrors.NotFound(query.ArtifactId)
            : new TournamentArtifactFileDto(
                blob.Content,
                blob.Length,
                artifact.File.ContentType,
                artifact.Name + TournamentArtifactFiles.ExtensionFor(artifact.File.ContentType));
    }
}