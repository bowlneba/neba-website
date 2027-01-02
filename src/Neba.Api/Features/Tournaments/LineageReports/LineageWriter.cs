using System.Diagnostics.CodeAnalysis;
using System.Net.Mime;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.ServiceDefaults.Time;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.LineageReports;

/// <summary>Makes, or remakes, a tournament's official lineage statement: the stored figures and the saved PDF.</summary>
[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Each parameter is a separate service the writer uses; a parameter object would only hide the count.")]
internal sealed class LineageWriter(
    AppDbContext appDbContext,
    LineageReader reader,
    ReportHeadingReader headingReader,
    IFileStorageService fileStorageService,
    IKeyedLockProvider keyedLocks,
    IBackgroundJobScheduler backgroundJobScheduler,
    IFusionCache cache,
    TimeProvider timeProvider)
{
    private const string Folder = TournamentArtifactFiles.Folder + "/reports";
    private const string ArtifactName = "Lineage Statement";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<LineageFigures>> MakeAsync(
        TournamentId id, bool includeSquads, bool acceptsProjected, CancellationToken cancellationToken)
    {
        using var held = await keyedLocks.TryAcquireAsync(LineageLock.Key(id), LockWait, cancellationToken);
        if (held is null)
        {
            return TournamentLineageErrors.Busy;
        }

        var lineage = await appDbContext.TournamentLineages
            .SingleOrDefaultAsync(l => l.TournamentId == id, cancellationToken);

        var read = await reader.ReadAsync(id, lineage?.TypedFinalsGames, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        if (lineage is null)
        {
            return TournamentLineageErrors.NoRate;
        }

        var now = timeProvider.GetUtcNow();
        var prepared = lineage.PrepareOfficial(read.Value.Games, acceptsProjected, now);
        if (prepared.IsError)
        {
            return prepared.Errors;
        }

        // No estimate mark, whatever the figures hold: staff chose to make it official.
        var sheet = LineageSheetBuilder.Build(
            await headingReader.ReadAsync(id, cancellationToken), read.Value.Games, lineage.LineageRate,
            lineage.TrophyDonation, includeSquads, isEstimate: false,
            NebaTime.ToEastern(now));

        var file = await UploadAsync(LineageDocument.Generate(sheet), read.Value.StartDate, cancellationToken);
        StoredFile? replaced = null;

        try
        {
            var artifact = lineage.Official?.ArtifactId is { } artifactId
                ? await appDbContext.TournamentArtifacts
                    .SingleOrDefaultAsync(a => a.Id == artifactId, cancellationToken)
                : null;

            if (artifact is null)
            {
                var created = TournamentArtifact.Create(
                    id,
                    new TournamentArtifactDetails
                    {
                        Name = ArtifactName,
                        Category = ArtifactCategory.Financial,
                        Audience = ArtifactAudience.StaffOnly
                    },
                    file, [], TournamentArtifact.ReportAuthor, now);
                if (created.IsError)
                {
                    await fileStorageService.DeleteAsync(file.Container, file.Path, CancellationToken.None);
                    return created.Errors;
                }

                artifact = created.Value;
                appDbContext.TournamentArtifacts.Add(artifact);
            }
            else
            {
                replaced = artifact.File;
                artifact.ReplaceFile(file, now);
            }

            lineage.RecordOfficial(prepared.Value, artifact.Id);
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Nothing points at the new file.
            await fileStorageService.DeleteAsync(file.Container, file.Path, CancellationToken.None);
            throw;
        }

        // The file is recorded, so a cancelled request must not leave the old one listed.
        await cache.RemoveByTagAsync($"neba:tournaments:{id}", token: CancellationToken.None);

        if (replaced is not null)
        {
            backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
            {
                Files = [new BlobReference { Container = replaced.Container, Path = replaced.Path }]
            });
        }

        return lineage.Official!;
    }

    // A new path each time, so an address already fetched never changes under its reader.
    private async Task<StoredFile> UploadAsync(byte[] pdf, DateOnly startDate, CancellationToken cancellationToken)
    {
        var path = $"{Folder}/{Ulid.NewUlid()}-{startDate:yyyy-MM-dd}-lineage.pdf";
        await using var content = new MemoryStream(pdf);

        await fileStorageService.UploadFileAsync(
            TournamentArtifactFiles.Container,
            path,
            content,
            MediaTypeNames.Application.Pdf,
            new Dictionary<string, string>(),
            cancellationToken);

        return new()
        {
            Container = TournamentArtifactFiles.Container,
            Path = path,
            ContentType = MediaTypeNames.Application.Pdf,
            SizeInBytes = pdf.Length
        };
    }
}