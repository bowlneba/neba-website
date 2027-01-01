using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.AnnounceOilPatternToDiscord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.EvictOilPatternRevealCache;
using Neba.Api.Features.Tournaments.SetTournamentOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.SetTournamentOilPattern;

[IntegrationTest]
[Component("Tournaments")]
public sealed class SetTournamentOilPatternCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private ServiceProvider _serviceProvider = null!;
    private readonly Mock<IDisposable> _lockHandle = new(MockBehavior.Strict);
    private readonly FakeLogger<SetTournamentOilPatternCommandHandler> _logger = new();

    private void ShouldHaveLogged(string message)
    {
        var record = _logger.Collector.GetSnapshot().Where(r => r.Message.Contains(message, StringComparison.Ordinal)).ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
    }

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

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Delay = new OilPatternAnnouncementSettings().Delay;

    private SetTournamentOilPatternCommandHandler CreateHandler(IBackgroundJobScheduler? scheduler = null, IKeyedLockProvider? keyedLocks = null)
        => new(
            _dbContext,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            keyedLocks ?? AvailableLock(),
            scheduler ?? new Mock<IBackgroundJobScheduler>(MockBehavior.Strict).Object,
            new FakeTimeProvider(Now),
            Options.Create(new OilPatternAnnouncementSettings()),
            _logger);

    private static SetTournamentOilPatternCommand Command(
        TournamentId tournamentId, OilPatternId oilPatternId, DateTimeOffset? revealAt = null)
        => new() { TournamentId = tournamentId, OilPatternId = oilPatternId, RevealDateTime = revealAt };

    private async Task<OilPattern> SeedPatternAsync(string name, CancellationToken ct)
    {
        var oilPattern = OilPatternFactory.Create(name: name);
        await _dbContext.OilPatterns.AddAsync(oilPattern, ct);
        await _dbContext.SaveChangesAsync(ct);

        return oilPattern;
    }

    private async Task<Tournament> SeedTournamentAsync(
        OilPattern? oilPattern = null, DateTimeOffset? revealAt = null, CancellationToken ct = default)
    {
        var season = SeasonFactory.Create(startDate: new DateOnly(2025, 9, 1), endDate: new DateOnly(2026, 8, 31));
        await _dbContext.Seasons.AddAsync(season, ct);
        var tournament = TournamentFactory.Create(seasonId: season.Id, oilPatternRevealDateTime: revealAt);

        if (oilPattern is not null)
        {
            await _dbContext.OilPatterns.AddAsync(oilPattern, ct);
            tournament.AddOilPattern(oilPattern.Id, TournamentRound.Qualifying);
        }

        await _dbContext.Tournaments.AddAsync(tournament, ct);
        await _dbContext.SaveChangesAsync(ct);
        _dbContext.ChangeTracker.Clear();

        return tournament;
    }

    private Task<Tournament> LoadAsync(TournamentId id, CancellationToken ct)
        => _dbContext.Tournaments.AsNoTracking().Include(t => t.OilPatterns).SingleAsync(t => t.Id == id, ct);

    private async Task SeedCacheAsync(Tournament tournament, CancellationToken ct)
    {
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        await cache.GetOrSetAsync("detail", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{tournament.Id}"], token: ct);
        await cache.GetOrSetAsync("list", _ => Task.FromResult("stale"), tags: [$"neba:tournaments:{tournament.SeasonId}"], token: ct);
    }

    private async Task ShouldHaveEvictedCacheAsync(CancellationToken ct)
    {
        var cache = _serviceProvider.GetRequiredService<IFusionCache>();
        (await cache.GetOrSetAsync("detail", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
        (await cache.GetOrSetAsync("list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    private IKeyedLockProvider AvailableLock()
    {
        _lockHandle.Setup(h => h.Dispose());
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_lockHandle.Object);

        return locks.Object;
    }

    [Fact(DisplayName = "HandleAsync returns a conflict and reads nothing while another write holds the tournament's lock")]
    public async Task HandleAsync_ShouldReturnBusy_WhenLockIsNotAcquired()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks
            .Setup(l => l.TryAcquireAsync($"tournament-oil-pattern:{tournamentId}", TimeSpan.FromSeconds(10), ct))
            .ReturnsAsync((IDisposable?)null);
        var handler = CreateHandler(keyedLocks: locks.Object);

        // Act
        var result = await handler.HandleAsync(Command(tournamentId, OilPatternId.New()), ct);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.OilPatternBusy");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact(DisplayName = "HandleAsync returns not found when the tournament does not exist")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(Command(TournamentId.New(), OilPatternId.New()), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync returns a conflict when the pattern is deleted while being set")]
    public async Task HandleAsync_ShouldReturnConflict_WhenOilPatternIsDeletedMidSave()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct: ct);
        var newPattern = await SeedPatternAsync("Viper", ct);
        _dbContext.ChangeTracker.Clear();

        _dbContext.SavingChanges += (_, _) =>
        {
            using var other = fixture.CreateDbContext();
            other.OilPatterns.Where(p => p.Id == newPattern.Id).ExecuteDelete();
        };

        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(Command(tournament.Id, newPattern.Id), ct);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.OilPatternNotFound");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        ShouldHaveLogged("was deleted while being set");
    }

    [Fact(DisplayName = "HandleAsync returns a conflict and keeps the old pattern when the new one is not in the library")]
    public async Task HandleAsync_ShouldReturnConflict_WhenOilPatternIsUnknown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var oldPattern = OilPatternFactory.Create();
        var tournament = await SeedTournamentAsync(oldPattern, ct: ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(Command(tournament.Id, OilPatternId.New()), ct);

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.OilPatternNotFound");
        (await LoadAsync(tournament.Id, ct)).OilPatterns.ShouldHaveSingleItem().OilPatternId.ShouldBe(oldPattern.Id);
    }

    [Fact(DisplayName = "HandleAsync replaces the old pattern's row and clears the cached detail and season list")]
    public async Task HandleAsync_ShouldReplacePatternAndClearCaches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(OilPatternFactory.Create(), ct: ct);
        var newPattern = await SeedPatternAsync("Viper", ct);
        await SeedCacheAsync(tournament, ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(Command(tournament.Id, newPattern.Id), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await LoadAsync(tournament.Id, ct)).OilPatterns.ShouldHaveSingleItem().OilPatternId.ShouldBe(newPattern.Id);
        await ShouldHaveEvictedCacheAsync(ct);
        _lockHandle.Verify(h => h.Dispose(), Times.Once);
    }

    [Fact(DisplayName = "HandleAsync schedules the eviction and the announcement for a future reveal time")]
    public async Task HandleAsync_ShouldScheduleJobs_WhenRevealIsInFuture()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct: ct);
        var pattern = await SeedPatternAsync("Viper", ct);
        var revealAt = Now.AddDays(3);
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Schedule(It.IsAny<EvictOilPatternRevealCacheJob>(), revealAt)).Returns("evict");
        scheduler.Setup(s => s.Schedule(It.IsAny<AnnounceOilPatternToDiscordJob>(), revealAt + Delay)).Returns("announce");
        var handler = CreateHandler(scheduler.Object);

        // Act
        var result = await handler.HandleAsync(Command(tournament.Id, pattern.Id, revealAt), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await LoadAsync(tournament.Id, ct)).OilPatternRevealDateTime.ShouldBe(revealAt);
        scheduler.VerifyAll();
    }

    [Fact(DisplayName = "HandleAsync still clears the caches and schedules the jobs when the request is cancelled after the save")]
    public async Task HandleAsync_ShouldFinishFollowUp_WhenCancelledAfterSave()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct: ct);
        var pattern = await SeedPatternAsync("Viper", ct);
        await SeedCacheAsync(tournament, ct);
        var revealAt = Now.AddDays(3);
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Schedule(It.IsAny<EvictOilPatternRevealCacheJob>(), revealAt)).Returns("evict");
        scheduler.Setup(s => s.Schedule(It.IsAny<AnnounceOilPatternToDiscordJob>(), revealAt + Delay)).Returns("announce");
        var handler = CreateHandler(scheduler.Object);
        using var request = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _dbContext.SavedChanges += (_, _) => request.Cancel();

        // Act
        var result = await handler.HandleAsync(Command(tournament.Id, pattern.Id, revealAt), request.Token);

        // Assert
        result.IsError.ShouldBeFalse();
        await ShouldHaveEvictedCacheAsync(ct);
        scheduler.VerifyAll();
    }

    [Theory(DisplayName = "HandleAsync plans the announcement again only when the reveal time moves")]
    [InlineData(3, 0, TestDisplayName = "Same time")]
    [InlineData(5, 1, TestDisplayName = "Moved time")]
    public async Task HandleAsync_ShouldReannounce_OnlyWhenRevealMoves(int newDays, int expectedAnnouncements)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var pattern = OilPatternFactory.Create();
        var tournament = await SeedTournamentAsync(pattern, Now.AddDays(3), ct);
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Schedule(It.IsAny<EvictOilPatternRevealCacheJob>(), Now.AddDays(newDays))).Returns("evict");
        scheduler.Setup(s => s.Schedule(It.IsAny<AnnounceOilPatternToDiscordJob>(), Now.AddDays(newDays) + Delay)).Returns("announce");
        var handler = CreateHandler(scheduler.Object);

        // Act
        var result = await handler.HandleAsync(Command(tournament.Id, pattern.Id, Now.AddDays(newDays)), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        scheduler.Verify(
            s => s.Schedule(It.IsAny<AnnounceOilPatternToDiscordJob>(), It.IsAny<DateTimeOffset>()),
            Times.Exactly(expectedAnnouncements));
    }

    [Fact(DisplayName = "HandleAsync schedules nothing for a reveal time that has passed")]
    public async Task HandleAsync_ShouldScheduleNothing_WhenRevealHasPassed()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct: ct);
        var pattern = await SeedPatternAsync("Viper", ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(Command(tournament.Id, pattern.Id, Now.AddDays(-1)), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await LoadAsync(tournament.Id, ct)).OilPatternRevealDateTime.ShouldBe(Now.AddDays(-1));
    }
}