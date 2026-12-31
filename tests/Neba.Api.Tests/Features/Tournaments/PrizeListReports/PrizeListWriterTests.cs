using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.Api.Storage;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.PrizeListReports;

[IntegrationTest]
[Component("Tournaments")]
public sealed class PrizeListWriterTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 10, 4);

    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly Season _season = SeasonFactory.Create(startDate: new(2026, 1, 1), endDate: new(2026, 12, 31));
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private readonly List<string> _uploaded = [];
    private readonly List<string> _deleted = [];
    private readonly List<DeleteStoredFilesJob> _jobs = [];
    private int _failingUpload;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _dbContext.Add(_season);
        await _dbContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _cache.Dispose();
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<Bowler> AddBowlerAsync(string lastName, DateOnly? born = null, string? usbcId = null)
    {
        var bowler = BowlerFactory.Create(
            name: NameFactory.Create(lastName: lastName), dateOfBirth: born ?? new DateOnly(1980, 1, 1), usbcId: usbcId);
        _dbContext.Add(bowler);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    // Each bowler's place is their position in the list, and their two games are the given score and score + 10.
    private async Task<Tournament> AddTournamentAsync(
        IReadOnlyList<(Bowler Bowler, int Score, decimal Prize)> field,
        TournamentType? type = null,
        DateOnly? date = null,
        decimal entryFee = 100m,
        IReadOnlyList<Bowler>? finalists = null)
    {
        var ct = TestContext.Current.CancellationToken;
        var day = date ?? Day;
        var tournament = TournamentFactory.Create(
            tournamentType: type, startDate: day, endDate: day, seasonId: _season.Id, entryFee: entryFee);
        tournament.AddSquad(new DateTimeOffset(day, new TimeOnly(15, 0), TimeSpan.Zero)).IsError.ShouldBeFalse();
        tournament.CompleteTournament(entryCount: 100).IsError.ShouldBeFalse();
        for (var i = 0; i < field.Count; i++)
        {
            tournament.AddResult(field[i].Bowler.Id, i + 1, field[i].Prize, 10).IsError.ShouldBeFalse();
        }

        tournament.MarkResultsRecorded(SidePrizeFactsFactory.ValidResultsRecordedAt).IsError.ShouldBeFalse();
        var seed = 1;
        foreach (var finalist in finalists ?? [])
        {
            tournament.PutFinalist(new(finalist.Id, seed++)).IsError.ShouldBeFalse();
        }

        _dbContext.Add(tournament);
        var squadId = tournament.Squads.Single().Id;
        foreach (var (bowler, score, _) in field)
        {
            _dbContext.AddRange(
                SquadScoreFactory.Create(squadId, bowler.Id, 1, score),
                SquadScoreFactory.Create(squadId, bowler.Id, 2, score + 10));
        }

        await _dbContext.SaveChangesAsync(ct);

        return tournament;
    }

    private async Task<ErrorOr<SavedPrizeListCopies>> MakeAsync(TournamentId id, bool locked = true)
    {
        await using var db = fixture.CreateDbContext();

        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(
                PrizeListLock.Key(id), TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken))
            .ReturnsAsync(locked ? held.Object : null);

        var storage = new Mock<IFileStorageService>(MockBehavior.Strict);
        storage
            .Setup(s => s.UploadFileAsync(
                TournamentArtifactFiles.Container, It.IsAny<string>(), It.IsAny<Stream>(), "application/pdf",
                It.IsAny<IDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .Returns((string _, string path, Stream _, string _, IDictionary<string, string> _, CancellationToken _) =>
            {
                if (_uploaded.Count + 1 == _failingUpload)
                {
                    return Task.FromException(new IOException("Storage is down."));
                }

                _uploaded.Add(path);
                return Task.CompletedTask;
            });
        storage
            .Setup(s => s.DeleteAsync(TournamentArtifactFiles.Container, It.IsAny<string>(), CancellationToken.None))
            .Returns((string _, string path, CancellationToken _) =>
            {
                _deleted.Add(path);
                return Task.FromResult(true);
            });

        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler
            .Setup(s => s.Enqueue(It.IsAny<DeleteStoredFilesJob>()))
            .Callback<DeleteStoredFilesJob>(_jobs.Add)
            .Returns("job");

        var reader = new PrizeListReader(
            db,
            new QualifyingFieldReader(db),
            new FinalsCutReader(db),
            new BowlerTitlesReader(db),
            new TournamentEntryCountReader(db),
            new FinalsMatchPlayReader(db));
        var heading = new ReportHeadingReader(
            db, storage.Object, new Mock<IImageResizer>(MockBehavior.Strict).Object, _cache,
            NullLogger<ReportHeadingReader>.Instance);

        return await new PrizeListWriter(
                db, reader, heading, storage.Object, locks.Object, scheduler.Object, _cache, TimeProvider.System)
            .MakeAsync(id, TestContext.Current.CancellationToken);
    }

    private async Task<Tournament> AddSavedTournamentAsync()
    {
        var bowler = await AddBowlerAsync("Solo");
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);
        _dbContext.Add(TournamentPrizeListFactory.CreateSaved(
            [SidePrizeDefinitionFactory.Ball(bowler.Id)], tournament.Id));
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return tournament;
    }

    private async Task<List<TournamentArtifact>> ArtifactsAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.TournamentArtifacts
            .AsNoTracking()
            .OrderBy(a => a.Name)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "MakeAsync should refuse when another save holds the lock")]
    public async Task MakeAsync_ShouldReturnBusy_WhenLockIsHeld()
    {
        // Arrange
        // Act
        var result = await MakeAsync(TournamentId.New(), locked: false);

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.Busy);
    }

    [Fact(DisplayName = "MakeAsync should give not found for an unknown tournament")]
    public async Task MakeAsync_ShouldGiveNotFound()
    {
        // Arrange
        // Act
        var result = await MakeAsync(TournamentId.New());

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "MakeAsync should refuse a list that was never saved")]
    public async Task MakeAsync_ShouldRefuse_WhenNotSaved()
    {
        // Arrange
        var bowler = await AddBowlerAsync("Solo");
        var tournament = await AddTournamentAsync([(bowler, 250, 500m)]);

        // Act
        var result = await MakeAsync(tournament.Id);

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.NotSaved);
        _uploaded.ShouldBeEmpty();
    }

    [Fact(DisplayName = "MakeAsync should refuse a tournament that is not open for prizes")]
    public async Task MakeAsync_ShouldRefuse_WhenNotOpen()
    {
        // Arrange
        var tournament = TournamentFactory.Create(startDate: Day, endDate: Day, seasonId: _season.Id);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        var result = await MakeAsync(tournament.Id);

        // Assert
        result.FirstError.ShouldBe(TournamentPrizeListErrors.NotOpen);
    }

    [Fact(DisplayName = "MakeAsync should keep a public list and a staff-only USBC copy")]
    public async Task MakeAsync_ShouldMakeBothCopies()
    {
        // Arrange
        var tournament = await AddSavedTournamentAsync();

        // Act
        var result = await MakeAsync(tournament.Id);

        // Assert
        var artifacts = await ArtifactsAsync();
        artifacts.Select(a => (a.Name, a.Audience)).ShouldBe(
        [
            ("Prize List", ArtifactAudience.Public),
            ("Prize List (USBC)", ArtifactAudience.StaffOnly)
        ]);
        result.Value.Public.ArtifactId.ShouldBe(artifacts[0].Id);
        result.Value.Usbc.ArtifactId.ShouldBe(artifacts[1].Id);
        artifacts.Select(a => a.File.Path).ShouldBe(_uploaded);
        _uploaded[0].ShouldEndWith("-2026-10-04-prize-list.pdf");
        _uploaded[1].ShouldEndWith("-2026-10-04-prize-list-usbc.pdf");
        artifacts.ShouldAllBe(a => a.SourceFingerprint!.Length == 64);
        _jobs.ShouldBeEmpty();
    }

    [Fact(DisplayName = "MakeAsync should replace both files and drop the old ones")]
    public async Task MakeAsync_ShouldReplaceCopies()
    {
        // Arrange
        var tournament = await AddSavedTournamentAsync();
        await MakeAsync(tournament.Id);
        var first = _uploaded.ToList();

        // Act
        await MakeAsync(tournament.Id);

        // Assert
        (await ArtifactsAsync()).Select(a => a.File.Path).ShouldBe(_uploaded.Skip(2));
        _jobs.ShouldHaveSingleItem().Files.Select(f => f.Path).ShouldBe(first, ignoreOrder: true);
    }

    [Fact(DisplayName = "A make that fails part way should keep the old copies and remove its own files")]
    public async Task MakeAsync_ShouldKeepOldCopies_WhenUploadFails()
    {
        // Arrange
        var tournament = await AddSavedTournamentAsync();
        await MakeAsync(tournament.Id);
        var first = _uploaded.ToList();
        _failingUpload = 4;

        // Act
        var make = () => MakeAsync(tournament.Id);

        // Assert
        await make.ShouldThrowAsync<IOException>();
        (await ArtifactsAsync()).Select(a => a.File.Path).ShouldBe(first);
        _deleted.ShouldBe([_uploaded[2]]);
    }
}
