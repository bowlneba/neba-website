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

namespace Neba.Api.Features.Tournaments.PrizeListReports;

internal sealed record SavedPrizeListCopy(TournamentArtifactId ArtifactId, DateTimeOffset MadeAtUtc);

internal sealed record SavedPrizeListCopies(SavedPrizeListCopy Public, SavedPrizeListCopy Usbc);

/// <summary>Makes, or remakes, a tournament's public prize list and its USBC copy, both or neither.</summary>
[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Each parameter is a separate service the writer uses; a parameter object would only hide the count.")]
internal sealed class PrizeListWriter(
    AppDbContext appDbContext,
    PrizeListReader reader,
    ReportHeadingReader headingReader,
    IFileStorageService fileStorageService,
    IKeyedLockProvider keyedLocks,
    IBackgroundJobScheduler backgroundJobScheduler,
    IFusionCache cache,
    TimeProvider timeProvider)
{
    private const string Folder = TournamentArtifactFiles.Folder + "/reports";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<SavedPrizeListCopies>> MakeAsync(TournamentId id, CancellationToken cancellationToken)
    {
        using var held = await keyedLocks.TryAcquireAsync(PrizeListLock.Key(id), LockWait, cancellationToken);

        if (held is null)
        {
            return TournamentPrizeListErrors.Busy;
        }

        var read = await reader.ReadAsync(id, cancellationToken);

        if (read.IsError)
        {
            return read.Errors;
        }

        var data = read.Value;

        if (!data.IsOpen)
        {
            return TournamentPrizeListErrors.NotOpen;
        }

        if (data.SavedPrizes is not { } prizes)
        {
            return TournamentPrizeListErrors.NotSaved;
        }

        var model = PrizeListModelBuilder.Build(data, prizes);
        var heading = await headingReader.ReadAsync(id, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var printedAt = NebaTime.ToEastern(now);

        List<(PrizeListCopy Copy, StoredFile File)> uploaded = [];
        List<StoredFile> replaced = [];
        Dictionary<PrizeListCopy, TournamentArtifact> saved = [];

        try
        {
            foreach (var copy in PrizeListCopy.List.OrderBy(c => c.Value))
            {
                var pdf = PrizeListDocument.Generate(heading, printedAt, PrizeListContent.From(model, copy));
                uploaded.Add((copy, await UploadAsync(pdf, copy, data.StartDate, cancellationToken)));
            }

            var existing = await appDbContext.TournamentArtifacts
                .Where(a => a.TournamentId == id && a.PrizeListCopy != null)
                .ToListAsync(cancellationToken);

            foreach (var (copy, file) in uploaded)
            {
                var fingerprint = PrizeListModelBuilder.Fingerprint(model, copy);
                var artifact = existing.Find(a => a.PrizeListCopy == copy);

                if (artifact is null)
                {
                    artifact = TournamentArtifact.CreateFromPrizeList(id, copy, file, fingerprint, now);
                    appDbContext.TournamentArtifacts.Add(artifact);
                }
                else
                {
                    replaced.Add(artifact.File);
                    artifact.ReplacePrizeListFile(file, fingerprint, now);
                }

                saved[copy] = artifact;
            }

            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Nothing points at the new files.
            foreach (var (_, file) in uploaded)
            {
                await fileStorageService.DeleteAsync(file.Container, file.Path, CancellationToken.None);
            }

            throw;
        }

        // Both files are recorded, so a cancelled request must not leave the old list on the tournament page.
        await cache.RemoveByTagAsync($"neba:tournaments:{id}", token: CancellationToken.None);

        if (replaced.Count > 0)
        {
            backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
            {
                Files = [.. replaced.Select(f => new BlobReference { Container = f.Container, Path = f.Path })]
            });
        }

        return new SavedPrizeListCopies(
            new(saved[PrizeListCopy.Public].Id, now), new(saved[PrizeListCopy.Usbc].Id, now));
    }

    // A new path each time, so an address already fetched never changes under its reader.
    private async Task<StoredFile> UploadAsync(
        byte[] pdf, PrizeListCopy copy, DateOnly startDate, CancellationToken cancellationToken)
    {
        var suffix = copy == PrizeListCopy.Usbc ? "-usbc" : string.Empty;
        var path = $"{Folder}/{Ulid.NewUlid()}-{startDate:yyyy-MM-dd}-prize-list{suffix}.pdf";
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