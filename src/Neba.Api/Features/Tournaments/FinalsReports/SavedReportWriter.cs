using System.Net.Mime;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Storage;
using Neba.Api.Uploads;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>The public copy of a report, as it now stands.</summary>
internal sealed record SavedReport(
    TournamentArtifactId ArtifactId, DateTimeOffset SavedAtUtc, DateTimeOffset? OutdatedAtUtc);

/// <summary>
/// Makes or remakes a report's public copy. Staff and the job both save through here, under one lock for each
/// tournament and report, so two saves cannot leave two copies.
/// </summary>
internal sealed class SavedReportWriter(
    AppDbContext appDbContext,
    FinalsReportBuilder builder,
    IFileStorageService fileStorageService,
    IKeyedLockProvider keyedLocks,
    IBackgroundJobScheduler backgroundJobScheduler,
    IFusionCache cache,
    TimeProvider timeProvider)
{
    private const string Folder = TournamentArtifactFiles.Folder + "/reports";

    public static string LockKey(TournamentId tournamentId, FinalsReport report)
        => $"finals-report:{tournamentId}:{report.Segment}";

    /// <summary>Saves the report as it is now. Only a final report of a finished tournament is saved.</summary>
    public async Task<ErrorOr<SavedReport>> SaveAsync(
        TournamentId tournamentId, FinalsReport report, TimeSpan lockWait, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (!report.IsSaved)
        {
            throw new ArgumentException($"A {report.Name} is never saved.", nameof(report));
        }

        using var held = await keyedLocks.TryAcquireAsync(LockKey(tournamentId, report), lockWait, cancellationToken);

        if (held is null)
        {
            return TournamentErrors.ReportBeingSaved;
        }

        // Read before the data, so a change that arrives while the file is being made stays marked.
        var outdatedAtStart = await appDbContext.TournamentArtifacts
            .AsNoTracking()
            .Where(a => a.TournamentId == tournamentId && a.Report == report)
            .Select(a => a.OutdatedAtUtc)
            .SingleOrDefaultAsync(cancellationToken);

        var built = await BuildAsync(tournamentId, report, cancellationToken);

        if (built.IsError)
        {
            return built.Errors;
        }

        var file = await UploadAsync(built.Value, cancellationToken);

        TournamentArtifact artifact;
        StoredFile? replaced;

        try
        {
            (artifact, replaced) = await RecordAsync(tournamentId, report, file, outdatedAtStart, cancellationToken);
        }
        catch
        {
            // Nothing points at the new file.
            await fileStorageService.DeleteAsync(file.Container, file.Path, CancellationToken.None);
            throw;
        }

        await cache.RemoveByTagAsync($"neba:tournaments:{tournamentId}", token: cancellationToken);

        if (replaced is not null)
        {
            backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
            {
                Files = [new BlobReference { Container = replaced.Container, Path = replaced.Path }]
            });
        }

        return new SavedReport(artifact.Id, artifact.AddedAtUtc, artifact.OutdatedAtUtc);
    }

    private async Task<ErrorOr<FinalsReportFile>> BuildAsync(
        TournamentId tournamentId, FinalsReport report, CancellationToken cancellationToken)
    {
        var subject = await builder.ReadAsync(tournamentId, cancellationToken);

        if (subject.IsError)
        {
            return subject.Errors;
        }

        var status = subject.Value.Tournament.Status;

        if (status != TournamentStatus.Completed && status != TournamentStatus.Truncated)
        {
            return TournamentErrors.ReportNotCompleted;
        }

        var state = FinalsReportBuilder.Describe(subject.Value, report);

        if (state.CannotPrint is { } reason)
        {
            return reason;
        }

        if (state.Version != FinalsReportVersion.Final)
        {
            return report == FinalsReport.CutSheet
                ? TournamentErrors.SquadsStillToScore
                : TournamentErrors.MatchPlayNotComeOver;
        }

        return await builder.PrintAsync(
            subject.Value, report, round: null, includeUndetermined: true, cancellationToken);
    }

    // A new path each time, so an address already fetched never changes under its reader.
    private async Task<StoredFile> UploadAsync(FinalsReportFile built, CancellationToken cancellationToken)
    {
        var path = $"{Folder}/{Ulid.NewUlid()}-{built.FileName}";
        using var content = new MemoryStream(built.Pdf);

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
            SizeInBytes = built.Pdf.Length
        };
    }

    private async Task<(TournamentArtifact Artifact, StoredFile? Replaced)> RecordAsync(
        TournamentId tournamentId,
        FinalsReport report,
        StoredFile file,
        DateTimeOffset? outdatedAtStart,
        CancellationToken cancellationToken)
    {
        var artifact = await appDbContext.TournamentArtifacts
            .SingleOrDefaultAsync(a => a.TournamentId == tournamentId && a.Report == report, cancellationToken);
        var now = timeProvider.GetUtcNow();
        StoredFile? replaced = null;

        if (artifact is null)
        {
            artifact = TournamentArtifact.CreateFromReport(tournamentId, report, file, now);
            appDbContext.TournamentArtifacts.Add(artifact);
        }
        else
        {
            replaced = artifact.File;
            var markedSince = artifact.OutdatedAtUtc != outdatedAtStart ? artifact.OutdatedAtUtc : null;
            artifact.ReplaceFile(file, now);

            if (markedSince is { } at)
            {
                artifact.MarkOutdated(at);
            }
        }

        await appDbContext.SaveChangesAsync(cancellationToken);

        return (artifact, replaced);
    }
}
