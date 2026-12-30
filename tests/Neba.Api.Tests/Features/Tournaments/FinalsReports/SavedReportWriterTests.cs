using Azure.Storage.Blobs;

using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.BackgroundJobs;
using Neba.Api.Clock;
using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.FinalsReports;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.FinalsReports;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SavedReportWriterTests(AppDbContextFixture database, AzuriteFixture azurite)
    : IClassFixture<AppDbContextFixture>, IClassFixture<AzuriteFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2026, 7, 11, 13, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    private readonly List<DeleteStoredFilesJob> _deletions = [];
    private readonly List<AppDbContext> _contexts = [];
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly FusionCache _cache = new(new FusionCacheOptions());

    private Tournament _tournament = null!;
    private int _legacyId;

    private static AzureBlobStorageService Storage(BlobServiceClient client)
        => new(client, new StopwatchProvider(), NullLogger<AzureBlobStorageService>.Instance);

    public async ValueTask InitializeAsync()
    {
        await database.ResetAsync();

        var season = SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
        var date = DateOnly.FromDateTime(Morning.DateTime);
        _tournament = TournamentFactory.Create(
            startDate: date,
            endDate: date,
            seasonId: season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: Morning)],
            status: TournamentStatus.Completed,
            gamesPerSquad: 1,
            squadCutRatio: 5m,
            finalsRatio: 5m);

        await SaveAsync(season, _tournament);
        await SeedBowlerAsync(200);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            await context.DisposeAsync();
        }

        _lock.Dispose();
        _cache.Dispose();
        await database.ResetAsync();
    }

    [Fact(DisplayName = "The first save should make a public artifact with the report's name")]
    public async Task SaveAsync_ShouldCreateArtifact()
    {
        // Arrange

        // Act
        var saved = await SaveReportAsync();

        // Assert
        var artifact = await ReadArtifactAsync();
        artifact.Id.ShouldBe(saved.Value.ArtifactId);
        artifact.Name.ShouldBe("Cut Sheet");
        artifact.Audience.ShouldBe(ArtifactAudience.Public);
        artifact.File.Path.ShouldStartWith("tournaments/artifacts/reports/");
        (await ExistsAsync(artifact.File.Path)).ShouldBeTrue();
        _deletions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Saving again should keep the ID, write a new file and delete the old one")]
    public async Task SaveAsync_ShouldReplaceFile()
    {
        // Arrange
        var first = await SaveReportAsync();
        var oldPath = (await ReadArtifactAsync()).File.Path;

        // Act
        var second = await SaveReportAsync();

        // Assert
        second.Value.ArtifactId.ShouldBe(first.Value.ArtifactId);
        var artifact = await ReadArtifactAsync();
        artifact.File.Path.ShouldNotBe(oldPath);
        _deletions.Single().Files.Single().Path.ShouldBe(oldPath);
    }

    [Fact(DisplayName = "A failed database save should delete the new file")]
    public async Task SaveAsync_ShouldDeleteNewFile_WhenDatabaseSaveFails()
    {
        // Arrange
        var before = await ReportBlobsAsync();

        // Act
        var save = () => SaveReportAsync(new FailingSaveInterceptor());

        // Assert
        await save.ShouldThrowAsync<InvalidOperationException>();
        (await ReportBlobsAsync()).ShouldBe(before, ignoreOrder: true);
    }

    [Fact(DisplayName = "Two saves at once should leave one copy")]
    public async Task SaveAsync_ShouldLeaveOneCopy_WhenTwoRunAtOnce()
    {
        // Arrange

        // Act
        var results = await Task.WhenAll(SaveReportAsync(), SaveReportAsync());

        // Assert
        results[0].Value.ArtifactId.ShouldBe(results[1].Value.ArtifactId);
        await using var context = database.CreateDbContext();
        (await context.TournamentArtifacts.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
        _deletions.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A mark made while the file is being made should stay")]
    public async Task SaveAsync_ShouldKeepLaterMark()
    {
        // Arrange
        await SaveReportAsync();
        var marked = new DateTimeOffset(2026, 7, 12, 1, 0, 0, TimeSpan.Zero);

        // Act
        var saved = await SaveReportAsync(new MarkWhileBuildingInterceptor(database, marked));

        // Assert
        saved.Value.OutdatedAtUtc.ShouldBe(marked);
        (await ReadArtifactAsync()).OutdatedAtUtc.ShouldBe(marked);
    }

    [Fact(DisplayName = "A save should clear a mark that was there when it started")]
    public async Task SaveAsync_ShouldClearEarlierMark()
    {
        // Arrange
        await SaveReportAsync();
        await using (var context = database.CreateDbContext())
        {
            var artifact = await context.TournamentArtifacts.SingleAsync(TestContext.Current.CancellationToken);
            artifact.MarkOutdated(Morning);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var saved = await SaveReportAsync();

        // Assert
        saved.Value.OutdatedAtUtc.ShouldBeNull();
    }

    [Fact(DisplayName = "A bracket before match play should not be saved")]
    public async Task SaveAsync_ShouldSaveNothing_WhenNotFinal()
    {
        // Arrange

        // Act
        var result = await SaveReportAsync(report: FinalsReport.Bracket);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.MatchPlayNotComeOver);
        await using var context = database.CreateDbContext();
        (await context.TournamentArtifacts.AnyAsync(TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact(DisplayName = "A tournament that is not completed should not be saved")]
    public async Task SaveAsync_ShouldSaveNothing_WhenNotCompleted()
    {
        // Arrange
        await using (var context = database.CreateDbContext())
        {
            await context.Tournaments.ExecuteUpdateAsync(
                set => set.SetProperty(t => t.Status, TournamentStatus.Scheduled), TestContext.Current.CancellationToken);
        }

        // Act
        var result = await SaveReportAsync();

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.ReportNotCompleted);
    }

    [Fact(DisplayName = "A lock that cannot be had should give a conflict")]
    public async Task SaveAsync_ShouldReturnConflict_WhenLockHeld()
    {
        // Arrange
        await _lock.WaitAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await SaveReportAsync(wait: TimeSpan.Zero);

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.ReportBeingSaved);
    }

    [Fact(DisplayName = "Staff should be able to save a truncated tournament's report")]
    public async Task SaveAsync_ShouldSave_WhenTruncated()
    {
        // Arrange
        await using (var context = database.CreateDbContext())
        {
            await context.Tournaments.ExecuteUpdateAsync(
                set => set.SetProperty(t => t.Status, TournamentStatus.Truncated), TestContext.Current.CancellationToken);
        }

        // Act
        var result = await SaveReportAsync();

        // Assert
        (await ReadArtifactAsync()).Id.ShouldBe(result.Value.ArtifactId);
    }

    [Fact(DisplayName = "A completed tournament with a squad still to score should not be saved")]
    public async Task SaveAsync_ShouldSaveNothing_WhenSquadNotScored()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyId: 99);
        await SaveAsync(
            bowler,
            RegistrationFactory.Create(
                _tournament.Squads.Single().Id, bowler.Id, RegistrationStatus.Paid, legacyId: 99, hasLane: false));
        await using (var context = database.CreateDbContext())
        {
            await context.SquadScores.ExecuteDeleteAsync(TestContext.Current.CancellationToken);
        }

        // Act
        var result = await SaveReportAsync();

        // Assert
        result.FirstError.ShouldBe(TournamentErrors.SquadsStillToScore);
        await using var read = database.CreateDbContext();
        (await read.TournamentArtifacts.AnyAsync(TestContext.Current.CancellationToken)).ShouldBeFalse();
    }

    [Fact(DisplayName = "A save should drop what was cached for the tournament")]
    public async Task SaveAsync_ShouldEvictTheTournamentsCache()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _cache.SetAsync("artifacts", 1, tags: [$"neba:tournaments:{_tournament.Id}"], token: ct);

        // Act
        await SaveReportAsync();

        // Assert
        (await _cache.TryGetAsync<int>("artifacts", token: ct)).HasValue.ShouldBeFalse();
    }

    [Fact(DisplayName = "Asking to save a recap sheet should be a programming error")]
    public async Task SaveAsync_ShouldThrow_WhenReportIsNeverSaved()
    {
        // Arrange
        var report = FinalsReport.FinalsRecapSheet;

        // Act
        var save = () => SaveReportAsync(report: report);

        // Assert
        await save.ShouldThrowAsync<ArgumentException>();
    }

    private Task<ErrorOr<SavedReport>> SaveReportAsync(
        IInterceptor? interceptor = null, FinalsReport? report = null, TimeSpan? wait = null)
    {
        var context = database.CreateDbContext(interceptor is null ? [] : [interceptor]);
        _contexts.Add(context);

        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync(
                SavedReportWriter.LockKey(_tournament.Id, report ?? FinalsReport.CutSheet),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()))
            .Returns(async (string _, TimeSpan timeout, CancellationToken ct)
                => await _lock.WaitAsync(timeout, ct) ? new Release(_lock) : null);

        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Enqueue(It.IsAny<DeleteStoredFilesJob>()))
            .Callback<DeleteStoredFilesJob>(_deletions.Add)
            .Returns("job");

        var storage = Storage(azurite.BlobServiceClient);
        var builder = new FinalsReportBuilder(
            new QualifyingFieldReader(context),
            new FinalsMatchPlayReader(context),
            new FinalsCutReader(context),
            new ReportHeadingReader(context, storage, new Mock<IImageResizer>(MockBehavior.Strict).Object, _cache,
                NullLogger<ReportHeadingReader>.Instance),
            TimeProvider.System);

        return new SavedReportWriter(context, builder, storage, locks.Object, scheduler.Object, _cache, TimeProvider.System)
            .SaveAsync(
                _tournament.Id, report ?? FinalsReport.CutSheet, wait ?? Wait, TestContext.Current.CancellationToken);
    }

    private async Task<TournamentArtifact> ReadArtifactAsync()
    {
        await using var context = database.CreateDbContext();

        return await context.TournamentArtifacts.SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task<bool> ExistsAsync(string path)
        => await Storage(azurite.BlobServiceClient)
            .ExistsAsync(TournamentArtifactFiles.Container, path, TestContext.Current.CancellationToken);

    // The container is shared by every test in the class, so compare before and after.
    private async Task<IReadOnlyList<string>> ReportBlobsAsync()
    {
        var container = azurite.BlobServiceClient.GetBlobContainerClient(TournamentArtifactFiles.Container);
        List<string> names = [];

        if (await container.ExistsAsync(TestContext.Current.CancellationToken))
        {
            await foreach (var blob in container.GetBlobsAsync(cancellationToken: TestContext.Current.CancellationToken))
            {
                names.Add(blob.Name);
            }
        }

        return names;
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var context = database.CreateDbContext();
        context.AddRange(entities);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task SeedBowlerAsync(int score)
    {
        _legacyId++;
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(firstName: "Al", lastName: "Sample" + _legacyId), legacyId: _legacyId);

        await SaveAsync(bowler, SquadScoreFactory.Create(_tournament.Squads.Single().Id, bowler.Id, 1, score));
    }

    private sealed class Release(SemaphoreSlim held) : IDisposable
    {
        public void Dispose() => held.Release();
    }

    private sealed class FailingSaveInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The database is away.");
    }

    // Marks the copy the first time it is read after the starting read, as the event job would mid-build.
    private sealed class MarkWhileBuildingInterceptor(AppDbContextFixture database, DateTimeOffset at)
        : DbCommandInterceptor
    {
        private int _artifactReads;

        public override async ValueTask<InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command,
            CommandEventData eventData,
            InterceptionResult<System.Data.Common.DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("tournament_artifacts", StringComparison.Ordinal) && ++_artifactReads == 2)
            {
                await using var context = database.CreateDbContext();
                var artifact = await context.TournamentArtifacts.SingleAsync(cancellationToken);
                artifact.MarkOutdated(at);
                await context.SaveChangesAsync(cancellationToken);
            }

            return result;
        }
    }
}