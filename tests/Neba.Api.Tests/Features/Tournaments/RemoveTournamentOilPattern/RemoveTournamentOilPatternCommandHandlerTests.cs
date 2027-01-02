using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.RemoveTournamentOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.RemoveTournamentOilPattern;

[IntegrationTest]
[Component("Tournaments")]
public sealed class RemoveTournamentOilPatternCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private ServiceProvider _serviceProvider = null!;
    private readonly Mock<IDisposable> _lockHandle = new(MockBehavior.Strict);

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

    private RemoveTournamentOilPatternCommandHandler CreateHandler(IKeyedLockProvider? keyedLocks = null)
        => new(
            _dbContext,
            _serviceProvider.GetRequiredService<IFusionCache>(),
            keyedLocks ?? AvailableLock(),
            NullLogger<RemoveTournamentOilPatternCommandHandler>.Instance);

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
        var result = await handler.HandleAsync(new RemoveTournamentOilPatternCommand { TournamentId = tournamentId }, ct);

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
        var result = await handler.HandleAsync(new RemoveTournamentOilPatternCommand { TournamentId = TournamentId.New() }, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync deletes the pattern's row, clears the reveal time and clears the caches")]
    public async Task HandleAsync_ShouldRemovePatternAndClearCaches()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(
            OilPatternFactory.Create(), new DateTimeOffset(2026, 1, 4, 0, 0, 0, TimeSpan.Zero), ct);
        await SeedCacheAsync(tournament, ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new RemoveTournamentOilPatternCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = await LoadAsync(tournament.Id, ct);
        saved.OilPatterns.ShouldBeEmpty();
        saved.OilPatternRevealDateTime.ShouldBeNull();
        await ShouldHaveEvictedCacheAsync(ct);
        _lockHandle.Verify(h => h.Dispose(), Times.Once);
    }

    [Fact(DisplayName = "HandleAsync still clears the caches when the request is cancelled after the save")]
    public async Task HandleAsync_ShouldClearCaches_WhenCancelledAfterSave()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(OilPatternFactory.Create(), ct: ct);
        await SeedCacheAsync(tournament, ct);
        var handler = CreateHandler();
        using var request = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _dbContext.SavedChanges += (_, _) => request.Cancel();

        // Act
        var result = await handler.HandleAsync(new RemoveTournamentOilPatternCommand { TournamentId = tournament.Id }, request.Token);

        // Assert
        result.IsError.ShouldBeFalse();
        await ShouldHaveEvictedCacheAsync(ct);
    }

    [Fact(DisplayName = "HandleAsync succeeds when the tournament has no pattern")]
    public async Task HandleAsync_ShouldSucceed_WhenThereIsNoPattern()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournament = await SeedTournamentAsync(ct: ct);
        var handler = CreateHandler();

        // Act
        var result = await handler.HandleAsync(new RemoveTournamentOilPatternCommand { TournamentId = tournament.Id }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
    }
}