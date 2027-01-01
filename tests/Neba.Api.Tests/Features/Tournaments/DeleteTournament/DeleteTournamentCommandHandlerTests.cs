using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Database.Entities;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.DeleteTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EditTournament;
using Neba.Api.Uploads;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Series;
using Neba.TestFactory.Storage;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.DeleteTournament;

[IntegrationTest]
[Component("Tournaments")]
public sealed class DeleteTournamentCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private ServiceProvider _serviceProvider = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        var services = new ServiceCollection();
        services.AddFusionCache()
            .WithDefaultEntryOptions(options => options.Duration = TimeSpan.FromHours(1));
        _serviceProvider = services.BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
        await _serviceProvider.DisposeAsync();
    }

    // The lock's key is the tournament's, so any other key fails the test.
    private static IKeyedLockProvider Locks(bool granted = true)
    {
        var held = new Mock<IDisposable>(MockBehavior.Strict);
        held.Setup(l => l.Dispose());
        var mock = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        mock
            .Setup(l => l.TryAcquireAsync(
                It.Is<string>(key => key.StartsWith("side-prize-funds:", StringComparison.Ordinal)),
                TimeSpan.FromSeconds(30),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(granted ? held.Object : null);

        return mock.Object;
    }

    private DeleteTournamentCommandHandler CreateHandler(
        IBackgroundJobScheduler? backgroundJobScheduler = null,
        IKeyedLockProvider? locks = null)
    {
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var scheduler = backgroundJobScheduler ?? new Mock<IBackgroundJobScheduler>(MockBehavior.Strict).Object;
        return new DeleteTournamentCommandHandler(_dbContext, scheduler, locks ?? Locks(), cache);
    }

    private async Task<Tournament> SeedTournamentAsync(CancellationToken ct, StoredFile? logo = null)
    {
        var season = SeasonFactory.Create();
        await _dbContext.Seasons.AddAsync(season, ct);
        await _dbContext.SaveChangesAsync(ct);

        var tournament = TournamentFactory.Create(seasonId: season.Id, logo: logo);
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        return tournament;
    }

    [Fact(DisplayName = "HandleAsync evicts the cached season list of the deleted tournament's previous tournament")]
    public async Task HandleAsync_ShouldEvictPreviousTournamentSeasonList_WhenTournamentHasPreviousTournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlierSeason = SeasonFactory.Create(startDate: new DateOnly(2024, 1, 1), endDate: new DateOnly(2024, 12, 31));
        var season = SeasonFactory.Create(startDate: new DateOnly(2025, 1, 1), endDate: new DateOnly(2025, 12, 31));
        await _dbContext.Seasons.AddRangeAsync([earlierSeason, season], ct);
        var previous = TournamentFactory.Create(
            startDate: new DateOnly(2024, 3, 1), endDate: new DateOnly(2024, 3, 2), seasonId: earlierSeason.Id);
        await _dbContext.Tournaments.AddAsync(previous, ct);
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2025, 3, 1),
            endDate: new DateOnly(2025, 3, 2),
            seasonId: season.Id,
            previousTournament: PreviousTournamentFactsFactory.Create(previous.Id, previous.TournamentType, previous.EndDate));
        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("previous-season-list", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{earlierSeason.Id}"], token: ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync("previous-season-list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync returns Deleted when tournament does not exist")]
    public async Task HandleAsync_ShouldReturnDeleted_WhenTournamentDoesNotExist()
    {
        // Arrange
        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = TournamentId.New() };

        // Act
        var result = await handler.HandleAsync(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync returns Deleted when tournament exists")]
    public async Task HandleAsync_ShouldReturnDeleted_WhenTournamentExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync removes the tournament from the database when it exists")]
    public async Task HandleAsync_ShouldRemoveTournamentFromDatabase_WhenTournamentExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var stillExists = await _dbContext.Tournaments.AsNoTracking()
            .AnyAsync(t => t.Id == tournament.Id, ct);
        stillExists.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync does not modify the database when tournament does not exist")]
    public async Task HandleAsync_ShouldNotModifyDatabase_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var existingTournament = await SeedTournamentAsync(ct);
        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = TournamentId.New() };

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var stillExists = await _dbContext.Tournaments.AsNoTracking()
            .AnyAsync(t => t.Id == existingTournament.Id, ct);
        stillExists.ShouldBeTrue();
    }

    [Theory(DisplayName = "HandleAsync refuses to delete a tournament with a fine given or paid at it")]
    [InlineData(false, TestDisplayName = "Given there")]
    [InlineData(true, TestDisplayName = "Paid there")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenTournamentHasFines(bool paidThere)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var given = await SeedTournamentAsync(ct);
        var tournament = paidThere ? await SeedSecondTournamentAsync(given.SeasonId, ct) : given;
        var bowler = BowlerFactory.Create();
        var template = FineTemplateFactory.Create();
        var fine = BowlerFineFactory.Create(bowler.Id, template, givenTournamentId: given.Id);

        if (paidThere)
        {
            BowlerFineFactory.CreatePaid(fine, tournamentId: tournament.Id);
        }

        _dbContext.AddRange(bowler, template, fine);
        await _dbContext.SaveChangesAsync(ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.HasFines");
        (await _dbContext.Tournaments.AnyAsync(t => t.Id == tournament.Id, ct)).ShouldBeTrue();
    }

    [Theory(DisplayName = "HandleAsync refuses to delete a tournament only when a registration is paid")]
    [InlineData(true, TestDisplayName = "Paid")]
    [InlineData(false, TestDisplayName = "Reserved")]
    public async Task HandleAsync_ShouldRefuseDelete_OnlyWhenARegistrationIsPaid(bool paid)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id, squads: [SquadFactory.Create()]);
        var bowler = BowlerFactory.Create();
        _dbContext.AddRange(season, tournament, bowler);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.Registrations.Add(RegistrationFactory.Create(
            squadId: tournament.Squads.Single().Id,
            bowlerId: bowler.Id,
            status: paid ? RegistrationStatus.Paid : RegistrationStatus.Reserved));
        await _dbContext.SaveChangesAsync(ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBe(paid);
        if (paid)
        {
            result.FirstError.Code.ShouldBe("Tournament.HasPaidRegistrations");
        }

        (await _dbContext.Tournaments.AnyAsync(t => t.Id == tournament.Id, ct)).ShouldBe(paid);
    }

    [Theory(DisplayName = "HandleAsync refuses to delete a tournament only when a side prize fund has winners")]
    [InlineData(true, TestDisplayName = "Fund with a winner")]
    [InlineData(false, TestDisplayName = "Fund without winners")]
    public async Task HandleAsync_ShouldRefuseDelete_OnlyWhenASideFundHasWinners(bool hasWinner)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        var bowler = BowlerFactory.Create();
        var fund = SidePrizeFundFactory.Create(tournament.Id);
        if (hasWinner)
        {
            fund.ReplaceWinners(
                [SidePrizeFundWinnerDefinitionFactory.Create(bowler.Id)],
                SidePrizeFundFactsFactory.Create(bowlers: new Dictionary<BowlerId, SidePrizeFundBowler>
                {
                    [bowler.Id] = SidePrizeFundBowlerFactory.Create()
                })).IsError.ShouldBeFalse();
        }

        _dbContext.AddRange(season, tournament, bowler, fund);
        await _dbContext.SaveChangesAsync(ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBe(hasWinner);
        if (hasWinner)
        {
            result.FirstError.Code.ShouldBe("Tournament.HasSideFundWinners");
        }

        (await _dbContext.Tournaments.AnyAsync(t => t.Id == tournament.Id, ct)).ShouldBe(hasWinner);
    }

    [Fact(DisplayName = "HandleAsync should keep the tournament when someone else holds its side prize funds")]
    public async Task HandleAsync_ShouldReturnBusy_WhenSidePrizeFundsAreLocked()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var handler = CreateHandler(locks: Locks(granted: false));

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.FirstError.ShouldBe(SidePrizeFundErrors.Busy);
        (await _dbContext.Tournaments.AnyAsync(t => t.Id == tournament.Id, ct)).ShouldBeTrue();
    }

    private async Task<Tournament> SeedSecondTournamentAsync(SeasonId seasonId, CancellationToken ct)
    {
        var tournament = TournamentFactory.Create(seasonId: seasonId);
        _dbContext.Add(tournament);
        await _dbContext.SaveChangesAsync(ct);

        return tournament;
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error naming the Series when the tournament is a Series Stage")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenTournamentIsASeriesStage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var season = await _dbContext.Seasons.SingleAsync(ct);
        var series = SeriesFactory.CreateFor(season, [(tournament, StageKind.Qualifying, 8, null, null)], name: "Vincent Hall");
        await _dbContext.Series.AddAsync(series, ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.IsSeriesStage");
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Conflict);
        result.FirstError.Description.ShouldContain("Vincent Hall");
        (await _dbContext.Tournaments.CountAsync(ct)).ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when a Series takes its points date from the tournament")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenTournamentIsAPointsDate()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var season = await _dbContext.Seasons.SingleAsync(ct);
        var series = SeriesFactory.CreateFor(season, [], name: "Vincent Hall");
        await _dbContext.Series.AddAsync(series, ct);
        _dbContext.Entry(series).Property(s => s.PointsListTournamentId).CurrentValue = tournament.Id;
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.IsSeriesStage");
        (await _dbContext.Tournaments.CountAsync(ct)).ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync deletes the tournament once it is removed from its Series")]
    public async Task HandleAsync_ShouldDeleteTournament_AfterItIsRemovedFromItsSeries()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var season = await _dbContext.Seasons.SingleAsync(ct);
        var series = SeriesFactory.CreateFor(season, [(tournament, StageKind.Qualifying, 8, null, null)]);
        await _dbContext.Series.AddAsync(series, ct);
        await _dbContext.SaveChangesAsync(ct);

        var facts = new Dictionary<TournamentId, StageTournamentFacts>();
        series.ReplaceConfiguration([], null, facts).IsError.ShouldBeFalse();
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await _dbContext.Tournaments.CountAsync(ct)).ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the tournament has a historical champion")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenTournamentHasHistoricalChampion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);
        await _dbContext.SaveChangesAsync(ct);

        await _dbContext.Set<HistoricalTournamentChampion>()
            .AddAsync(HistoricalTournamentChampionFactory.Create(bowler: bowler, tournament: tournament), ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.HasHistoricalRecords");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the tournament has a historical entry")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenTournamentHasHistoricalEntry()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);

        await _dbContext.Set<HistoricalTournamentEntry>()
            .AddAsync(HistoricalTournamentEntryFactory.Create(tournament: tournament), ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.HasHistoricalRecords");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the tournament has a historical result")]
    public async Task HandleAsync_ShouldReturnConflictError_WhenTournamentHasHistoricalResult()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);
        await _dbContext.SaveChangesAsync(ct);

        await _dbContext.Set<HistoricalTournamentResult>()
            .AddAsync(HistoricalTournamentResultFactory.Create(bowler: bowler, tournament: tournament), ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.HasHistoricalRecords");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the tournament has finalists")]
    public async Task HandleAsync_ShouldReturnConflict_WhenTournamentHasFinalists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);
        await _dbContext.SaveChangesAsync(ct);

        var finalist = TournamentFinalistFactory.Create(bowler.Id);
        _dbContext.Add(finalist);
        _dbContext.Entry(finalist).Property(TournamentConfiguration.ForeignKeyName).CurrentValue =
            _dbContext.Entry(tournament).Property<int>(ShadowIdConfiguration.DefaultPropertyName).CurrentValue;
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.HasHistoricalRecords");
        result.FirstError.Description.ShouldContain("match play");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict error when the tournament has historical match play")]
    public async Task HandleAsync_ShouldReturnConflict_WhenTournamentHasHistoricalMatchPlay()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var bowler = BowlerFactory.Create();
        await _dbContext.Bowlers.AddAsync(bowler, ct);
        await _dbContext.SaveChangesAsync(ct);

        await _dbContext.Set<HistoricalMatchPlayResult>()
            .AddAsync(HistoricalMatchPlayResultFactory.Create(bowler: bowler, tournament: tournament), ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Tournament.HasHistoricalRecords");
    }

    [Fact(DisplayName = "HandleAsync does not delete the tournament when it has historical records")]
    public async Task HandleAsync_ShouldNotDeleteTournament_WhenTournamentHasHistoricalRecords()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);

        await _dbContext.Set<HistoricalTournamentEntry>()
            .AddAsync(HistoricalTournamentEntryFactory.Create(tournament: tournament), ct);
        await _dbContext.SaveChangesAsync(ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        var stillExists = await _dbContext.Tournaments.AsNoTracking()
            .AnyAsync(t => t.Id == tournament.Id, ct);
        stillExists.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync enqueues a file deletion job for the tournament logo when it exists")]
    public async Task HandleAsync_ShouldEnqueueFileDeletionJob_WhenTournamentHasLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var logo = StoredFileFactory.Create(container: "logo-container", path: "logo.jpg");
        var tournament = await SeedTournamentAsync(ct, logo: logo);

        DeleteTournamentFilesJob? enqueuedJob = null;
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Enqueue(It.IsAny<DeleteTournamentFilesJob>()))
            .Callback<DeleteTournamentFilesJob>(job => enqueuedJob = job)
            .Returns("job-id");
        var handler = CreateHandler(scheduler.Object);
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        await handler.HandleAsync(command, ct);

        // Assert
        enqueuedJob.ShouldNotBeNull();
        enqueuedJob.Files.ShouldContain(f => f.Container == logo.Container && f.Path == logo.Path);
        enqueuedJob.Files.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync does not enqueue a file deletion job when tournament has no logo")]
    public async Task HandleAsync_ShouldNotEnqueueFileDeletionJob_WhenTournamentHasNoLogo()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);

        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        var handler = CreateHandler(scheduler.Object);
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert — a strict mock with no Enqueue setup would throw if called
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync does not enqueue a file deletion job when tournament does not exist")]
    public async Task HandleAsync_ShouldNotEnqueueFileDeletionJob_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        var handler = CreateHandler(scheduler.Object);
        var command = new DeleteTournamentCommand { TournamentId = TournamentId.New() };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert — a strict mock with no Enqueue setup would throw if called
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync does not enqueue a file deletion job when tournament has historical records")]
    public async Task HandleAsync_ShouldNotEnqueueFileDeletionJob_WhenTournamentHasHistoricalRecords()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var logo = StoredFileFactory.Create(container: "logo-container", path: "logo.jpg");
        var tournament = await SeedTournamentAsync(ct, logo: logo);

        await _dbContext.Set<HistoricalTournamentEntry>()
            .AddAsync(HistoricalTournamentEntryFactory.Create(tournament: tournament), ct);
        await _dbContext.SaveChangesAsync(ct);

        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        var handler = CreateHandler(scheduler.Object);
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        var result = await handler.HandleAsync(command, ct);

        // Assert — a strict mock with no Enqueue setup would throw if called
        result.IsError.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync invalidates the tournament and season cache tags when tournament exists")]
    public async Task HandleAsync_ShouldInvalidateTournamentAndSeasonCacheTags_WhenTournamentExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();

        var tournamentCacheKey = $"neba:tournaments:{tournament.Id}:detail";
        var seasonCacheKey = $"neba:tournaments:{tournament.SeasonId}:list";

        await cache.GetOrSetAsync(
            tournamentCacheKey,
            _ => Task.FromResult("cached-tournament"),
            tags: [$"neba:tournaments:{tournament.Id}"],
            token: ct);
        await cache.GetOrSetAsync(
            seasonCacheKey,
            _ => Task.FromResult("cached-season-tournaments"),
            tags: [$"neba:tournaments:{tournament.SeasonId}"],
            token: ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        await handler.HandleAsync(command, ct);

        // Assert — a stale cached value would be returned by GetOrSetAsync instead of invoking the factory
        var tournamentCacheAfterDelete = await cache.GetOrSetAsync(
            tournamentCacheKey,
            _ => Task.FromResult("fresh-tournament"),
            token: ct);
        tournamentCacheAfterDelete.ShouldBe("fresh-tournament");

        var seasonCacheAfterDelete = await cache.GetOrSetAsync(
            seasonCacheKey,
            _ => Task.FromResult("fresh-season-tournaments"),
            token: ct);
        seasonCacheAfterDelete.ShouldBe("fresh-season-tournaments");
    }

    [Fact(DisplayName = "HandleAsync evicts the next tournament's cached reads and clears its link to the deleted tournament")]
    public async Task HandleAsync_ShouldEvictSuccessorCacheAndClearLink_WhenTournamentIsDeleted()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var previous = await SeedTournamentAsync(ct);
        var successor = TournamentFactory.Create(
            startDate: previous.EndDate.AddYears(1),
            endDate: previous.EndDate.AddYears(1),
            seasonId: previous.SeasonId,
            previousTournament: PreviousTournamentFactsFactory.Create(previous.Id, previous.TournamentType, previous.EndDate));
        await _dbContext.Tournaments.AddAsync(successor, ct);
        await _dbContext.SaveChangesAsync(ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("successor-detail", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{successor.Id}"], token: ct);

        // Act
        var result = await CreateHandler().HandleAsync(new DeleteTournamentCommand { TournamentId = previous.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync("successor-detail", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
        _dbContext.ChangeTracker.Clear();
        (await _dbContext.Tournaments.AsNoTracking().SingleAsync(t => t.Id == successor.Id, ct)).PreviousTournamentId.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync does not invalidate the cache when tournament does not exist")]
    public async Task HandleAsync_ShouldNotInvalidateCache_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string tournamentCacheKey = "neba:tournaments:some-id:detail";

        await cache.GetOrSetAsync(
            tournamentCacheKey,
            _ => Task.FromResult("cached-tournament"),
            tags: ["neba:tournaments:some-id"],
            token: ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = TournamentId.New() };

        // Act
        await handler.HandleAsync(command, ct);

        // Assert — the cached value survives since nothing was deleted
        var tournamentCacheAfterDelete = await cache.GetOrSetAsync(
            tournamentCacheKey,
            _ => Task.FromResult("fresh-tournament"),
            token: ct);
        tournamentCacheAfterDelete.ShouldBe("cached-tournament");
    }

    [Fact(DisplayName = "HandleAsync does not invalidate the cache when tournament has historical records")]
    public async Task HandleAsync_ShouldNotInvalidateCache_WhenTournamentHasHistoricalRecords()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);

        await _dbContext.Set<HistoricalTournamentEntry>()
            .AddAsync(HistoricalTournamentEntryFactory.Create(tournament: tournament), ct);
        await _dbContext.SaveChangesAsync(ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        var tournamentCacheKey = $"neba:tournaments:{tournament.Id}:detail";

        await cache.GetOrSetAsync(
            tournamentCacheKey,
            _ => Task.FromResult("cached-tournament"),
            tags: [$"neba:tournaments:{tournament.Id}"],
            token: ct);

        var handler = CreateHandler();
        var command = new DeleteTournamentCommand { TournamentId = tournament.Id };

        // Act
        await handler.HandleAsync(command, ct);

        // Assert — the cached value survives since nothing was deleted
        var tournamentCacheAfterDelete = await cache.GetOrSetAsync(
            tournamentCacheKey,
            _ => Task.FromResult("fresh-tournament"),
            token: ct);
        tournamentCacheAfterDelete.ShouldBe("cached-tournament");
    }

    [Fact(DisplayName = "HandleAsync evicts the eligible-bowlers cache tag when the tournament is deleted")]
    public async Task HandleAsync_ShouldEvictEligibleBowlersTag_WhenTournamentIsDeleted()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string key = "delete-eligible-bowlers-cache-test";
        await cache.GetOrSetAsync(key, _ => Task.FromResult("stale"), tags: [CacheDescriptors.Tournaments.EligibleBowlersTag], token: ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync(key, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync removes the tournament's artifacts and queues their files")]
    public async Task HandleAsync_ShouldRemoveArtifactsAndQueueFiles_WhenTournamentHasArtifacts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);
        var artifact = TournamentArtifactFactory.Create(tournamentId: tournament.Id);
        _dbContext.TournamentArtifacts.Add(artifact);
        await _dbContext.SaveChangesAsync(ct);

        DeleteStoredFilesJob? queued = null;
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler
            .Setup(s => s.Enqueue(It.IsAny<DeleteStoredFilesJob>()))
            .Callback<DeleteStoredFilesJob>(job => queued = job)
            .Returns("job-id");
        var handler = CreateHandler(scheduler.Object);

        // Act
        var result = await handler.HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await _dbContext.TournamentArtifacts.AnyAsync(ct)).ShouldBeFalse();
        queued.ShouldNotBeNull();
        var file = queued.Files.ShouldHaveSingleItem();
        file.Container.ShouldBe(artifact.File.Container);
        file.Path.ShouldBe(artifact.File.Path);
    }

    [Fact(DisplayName = "HandleAsync clears the sponsor page cache when the command is valid")]
    public async Task HandleAsync_ShouldInvalidateSponsorCacheTag_WhenCommandIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct);

        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        const string key = "sponsor-page-cache-test";
        await cache.GetOrSetAsync(key, _ => Task.FromResult("stale"), tags: ["neba:sponsorships"], token: ct);

        // Act
        var result = await CreateHandler().HandleAsync(new DeleteTournamentCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await cache.GetOrSetAsync(key, _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }
}