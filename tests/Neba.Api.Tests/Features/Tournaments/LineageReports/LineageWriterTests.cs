using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.LineageReports;
using Neba.Api.Features.Tournaments.MakeLineageOfficial;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.LineageReports;

[IntegrationTest]
[Component("Tournaments")]
public sealed class LineageWriterTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Morning = new(2026, 7, 11, 13, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season =
        SeasonFactory.Create(startDate: new DateOnly(2026, 1, 1), endDate: new DateOnly(2026, 12, 31));
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private readonly List<string> _uploaded = [];
    private readonly List<string> _deleted = [];
    private readonly List<DeleteStoredFilesJob> _jobs = [];

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    // One bowler who bowled both games. A Masters, so the finals games are whatever was typed.
    private async Task<Tournament> AddTournamentAsync(int? typedFinalsGames = 2, decimal? rate = 10m)
    {
        var bowler = BowlerFactory.Create();
        var tournament = TournamentFactory.Create(
            tournamentType: TournamentType.Masters,
            startDate: DateOnly.FromDateTime(Morning.DateTime),
            endDate: DateOnly.FromDateTime(Morning.DateTime),
            seasonId: _season.Id,
            squads: [SquadFactory.Create(bowlingDateTime: Morning)],
            gamesPerSquad: 2);
        var squadId = tournament.Squads.Single().Id;
        _dbContext.AddRange(
            bowler,
            tournament,
            SquadScoreFactory.Create(squadId, bowler.Id, 1, 200),
            SquadScoreFactory.Create(squadId, bowler.Id, 2, 210),
            TournamentLineageFactory.CreateWithAmounts(tournament.Id, rate, typedFinalsGames: typedFinalsGames));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task<ErrorOr<Updated>> MakeAsync(TournamentId id, bool acceptsProjected = false, bool locked = true)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();

        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(LineageLock.Key(id), TimeSpan.FromSeconds(30), ct))
            .ReturnsAsync(locked ? held.Object : null);

        var storage = new Mock<IFileStorageService>(MockBehavior.Strict);
        storage
            .Setup(s => s.UploadFileAsync(
                TournamentArtifactFiles.Container, It.IsAny<string>(), It.IsAny<Stream>(), "application/pdf",
                It.IsAny<IDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, Stream, string, IDictionary<string, string>, CancellationToken>(
                (_, path, _, _, _, _) => _uploaded.Add(path))
            .Returns(Task.CompletedTask);

        storage
            .Setup(s => s.DeleteAsync(TournamentArtifactFiles.Container, It.IsAny<string>(), CancellationToken.None))
            .Callback<string, string, CancellationToken>((_, path, _) => _deleted.Add(path))
            .ReturnsAsync(true);

        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler
            .Setup(s => s.Enqueue(It.IsAny<DeleteStoredFilesJob>()))
            .Callback<DeleteStoredFilesJob>(_jobs.Add)
            .Returns("job");

        var heading = new ReportHeadingReader(
            db, storage.Object, new Mock<IImageResizer>(MockBehavior.Strict).Object, _cache,
            NullLogger<ReportHeadingReader>.Instance);
        var writer = new LineageWriter(
            db, new LineageReader(db, new FinalsCutReader(db), TimeProvider.System), heading, storage.Object,
            locks.Object, scheduler.Object, _cache, TimeProvider.System);

        return await new MakeLineageOfficialCommandHandler(writer).HandleAsync(
            new MakeLineageOfficialCommand
            {
                TournamentId = id,
                IncludeSquads = true,
                AcceptsProjected = acceptsProjected
            },
            ct);
    }

    private async Task<(TournamentLineage Lineage, List<TournamentArtifact> Artifacts)> SavedAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();

        return (
            await db.TournamentLineages.AsNoTracking().SingleAsync(ct),
            await db.TournamentArtifacts.AsNoTracking().ToListAsync(ct));
    }

    [Fact(DisplayName = "Making it official should store the figures and one staff-only financial file")]
    public async Task MakeAsync_ShouldStoreFiguresAndFile()
    {
        // Arrange
        var tournament = await AddTournamentAsync();

        // Act
        var result = await MakeAsync(tournament.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        var (lineage, artifacts) = await SavedAsync();
        var artifact = artifacts.ShouldHaveSingleItem();
        artifact.Name.ShouldBe("Lineage Statement");
        artifact.Category.ShouldBe(ArtifactCategory.Financial);
        artifact.Audience.ShouldBe(ArtifactAudience.StaffOnly);
        artifact.File.Path.ShouldBe(_uploaded.ShouldHaveSingleItem());
        artifact.File.Path.ShouldEndWith("-2026-07-11-lineage.pdf");
        lineage.Official!.ArtifactId.ShouldBe(artifact.Id);
        lineage.Official.TotalGames.ShouldBe(4);
        lineage.Official.IncludesProjection.ShouldBeFalse();
        _jobs.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Making it official again should replace the figures and the file, and queue the old one")]
    public async Task MakeAsync_ShouldReplace_WhenMadeAgain()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        (await MakeAsync(tournament.Id)).IsError.ShouldBeFalse();
        var first = (await SavedAsync()).Artifacts.Single();
        await _dbContext.Database.ExecuteSqlRawAsync("UPDATE app.tournament_lineages SET lineage_rate = 9", ct);

        // Act
        var result = await MakeAsync(tournament.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        var (lineage, artifacts) = await SavedAsync();
        var artifact = artifacts.ShouldHaveSingleItem();
        artifact.Id.ShouldBe(first.Id);
        artifact.File.Path.ShouldBe(_uploaded[1]);
        lineage.Official!.Rate.ShouldBe(9m);
        _jobs.ShouldHaveSingleItem().Files.ShouldHaveSingleItem().Path.ShouldBe(first.File.Path);
    }

    [Fact(DisplayName = "A deleted file should be made again")]
    public async Task MakeAsync_ShouldRemakeDeletedArtifact()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        (await MakeAsync(tournament.Id)).IsError.ShouldBeFalse();
        await _dbContext.TournamentArtifacts.ExecuteDeleteAsync(ct);

        // Act
        var result = await MakeAsync(tournament.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        var (lineage, artifacts) = await SavedAsync();
        lineage.Official!.ArtifactId.ShouldBe(artifacts.ShouldHaveSingleItem().Id);
        _jobs.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Projected figures should be refused unless accepted")]
    public async Task MakeAsync_ShouldNeedAcceptance_WhenProjected()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        await _dbContext.SquadScores.ExecuteDeleteAsync(ct);
        var squadId = tournament.Squads.Single().Id;
        var bowler = await _dbContext.Bowlers.SingleAsync(ct);
        _dbContext.Add(RegistrationFactory.Create(squadId, bowler.Id, hasLane: false));
        await _dbContext.SaveChangesAsync(ct);

        // Act
        var refused = await MakeAsync(tournament.Id);
        var uploadedWhenRefused = _uploaded.Count;
        var accepted = await MakeAsync(tournament.Id, acceptsProjected: true);

        // Assert
        refused.FirstError.ShouldBe(TournamentLineageErrors.ProjectedNotAccepted);
        uploadedWhenRefused.ShouldBe(0);
        accepted.IsError.ShouldBeFalse();
        (await SavedAsync()).Lineage.Official!.IncludesProjection.ShouldBeTrue();
    }

    [Fact(DisplayName = "A tournament with nothing saved should ask for the rate")]
    public async Task MakeAsync_ShouldNeedRate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        await _dbContext.TournamentLineages.ExecuteDeleteAsync(ct);

        // Act
        var result = await MakeAsync(tournament.Id);

        // Assert
        result.FirstError.ShouldBe(TournamentLineageErrors.NoRate);
        _uploaded.ShouldBeEmpty();
    }

    [Fact(DisplayName = "MakeAsync should refuse when another save holds the lock")]
    public async Task MakeAsync_ShouldReturnBusy_WhenLockIsHeld()
    {
        // Arrange
        // Act
        var result = await MakeAsync(TournamentId.New(), locked: false);

        // Assert
        result.FirstError.ShouldBe(TournamentLineageErrors.Busy);
    }

    [Fact(DisplayName = "MakeAsync should give not found for an unknown tournament")]
    public async Task MakeAsync_ShouldGiveNotFound()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var result = await MakeAsync(id);

        // Assert
        result.FirstError.Code.ShouldBe(TournamentErrors.TournamentNotFound(id).Code);
    }

    [Fact(DisplayName = "A failed save should delete the file just uploaded")]
    public async Task MakeAsync_ShouldDeleteUpload_WhenSaveFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        await _dbContext.Database.ExecuteSqlRawAsync(
            "ALTER TABLE app.tournament_lineages ADD CONSTRAINT test_refuse CHECK (official_total_games IS NULL)", ct);

        try
        {
            // Act
            await Should.ThrowAsync<DbUpdateException>(() => MakeAsync(tournament.Id));

            // Assert
            _deleted.ShouldHaveSingleItem().ShouldBe(_uploaded.ShouldHaveSingleItem());
        }
        finally
        {
            await _dbContext.Database.ExecuteSqlRawAsync(
                "ALTER TABLE app.tournament_lineages DROP CONSTRAINT test_refuse", ct);
        }
    }

    [Fact(DisplayName = "Making it official should clear the tournament's cached pages")]
    public async Task MakeAsync_ShouldClearTournamentCache()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await AddTournamentAsync();
        await _cache.SetAsync("cached", "old", tags: [$"neba:tournaments:{tournament.Id}"], token: ct);

        // Act
        (await MakeAsync(tournament.Id)).IsError.ShouldBeFalse();

        // Assert
        (await _cache.TryGetAsync<string>("cached", token: ct)).HasValue.ShouldBeFalse();
    }
}