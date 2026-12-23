using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.DeleteOilPattern;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Tournaments.DeleteOilPattern;

[IntegrationTest]
[Component("Tournaments")]
public sealed class DeleteOilPatternCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private ServiceProvider _serviceProvider = null!;
    private readonly FakeLogger<DeleteOilPatternCommandHandler> _logger = new();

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

    private IFusionCache Cache => _serviceProvider.GetRequiredService<IFusionCache>();

    private Task<ErrorOr<Deleted>> HandleAsync(OilPatternId id)
        => new DeleteOilPatternCommandHandler(_dbContext, Cache, _logger)
            .HandleAsync(new DeleteOilPatternCommand { OilPatternId = id }, TestContext.Current.CancellationToken);

    private async Task<OilPatternId> SeedPatternAsync()
    {
        var oilPattern = OilPatternFactory.Create();
        await using var context = fixture.CreateDbContext();
        context.OilPatterns.Add(oilPattern);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return oilPattern.Id;
    }

    // Synchronous, so a SavingChanges handler can call it.
    private void SeedTournament(OilPatternId id, string name)
    {
        using var context = fixture.CreateDbContext();
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(name: name, seasonId: season.Id);
        tournament.AddOilPattern(id, TournamentRound.Qualifying);
        context.Seasons.Add(season);
        context.Tournaments.Add(tournament);
        context.SaveChanges();
    }

    private async Task<bool> ExistsAsync(OilPatternId id)
    {
        await using var context = fixture.CreateDbContext();
        return await context.OilPatterns.AnyAsync(p => p.Id == id, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "HandleAsync deletes an unused pattern and evicts the pattern list")]
    public async Task HandleAsync_ShouldDeleteAndEvict_WhenPatternIsUnused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedPatternAsync();
        await Cache.GetOrSetAsync("list", _ => Task.FromResult("stale"), tags: ["neba:oil-patterns"], token: ct);

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.IsError.ShouldBeFalse();
        (await ExistsAsync(id)).ShouldBeFalse();
        (await Cache.GetOrSetAsync("list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }

    [Fact(DisplayName = "HandleAsync reports a missing pattern as deleted")]
    public async Task HandleAsync_ShouldReturnDeleted_WhenPatternIsMissing()
    {
        // Arrange

        // Act
        var result = await HandleAsync(OilPatternId.New());

        // Assert
        result.Value.ShouldBe(Result.Deleted);
    }

    [Fact(DisplayName = "HandleAsync refuses a pattern in use and names the tournament")]
    public async Task HandleAsync_ShouldReturnConflict_WhenPatternIsUsed()
    {
        // Arrange
        var id = await SeedPatternAsync();
        SeedTournament(id, "Spring Classic");

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.InUse");
        result.FirstError.Description.ShouldContain("Spring Classic");
        (await ExistsAsync(id)).ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync refuses when a tournament takes the pattern during the delete")]
    public async Task HandleAsync_ShouldReturnConflict_WhenForeignKeyRefuses()
    {
        // Arrange
        var id = await SeedPatternAsync();
        _dbContext.SavingChanges += (_, _) => SeedTournament(id, "Fall Open");

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.InUse");
        result.FirstError.Description.ShouldContain("Fall Open");
        (await ExistsAsync(id)).ShouldBeTrue();
        ShouldHaveLogged("taken by a tournament");
    }

    [Fact(DisplayName = "HandleAsync refuses when the pattern changes during the delete")]
    public async Task HandleAsync_ShouldReturnConflict_WhenPatternChangesMidDelete()
    {
        // Arrange
        var id = await SeedPatternAsync();
        _dbContext.SavingChanges += (_, _) =>
        {
            using var other = fixture.CreateDbContext();
            other.OilPatterns.Where(p => p.Id == id)
                .ExecuteUpdate(setters => setters.SetProperty(p => p.Length, 45));
        };

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.FirstError.Code.ShouldBe("OilPattern.ConcurrentChange");
        (await ExistsAsync(id)).ShouldBeTrue();
        ShouldHaveLogged("changed while being deleted");
    }

    [Fact(DisplayName = "HandleAsync reports deleted when someone else deletes the pattern first")]
    public async Task HandleAsync_ShouldReturnDeleted_WhenPatternIsDeletedMidDelete()
    {
        // Arrange
        var id = await SeedPatternAsync();
        _dbContext.SavingChanges += (_, _) =>
        {
            using var other = fixture.CreateDbContext();
            other.OilPatterns.Where(p => p.Id == id).ExecuteDelete();
        };

        // Act
        var result = await HandleAsync(id);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync evicts the pattern list when the pattern is already gone")]
    public async Task HandleAsync_ShouldEvict_WhenPatternIsMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await Cache.GetOrSetAsync("list", _ => Task.FromResult("stale"), tags: ["neba:oil-patterns"], token: ct);

        // Act
        await HandleAsync(OilPatternId.New());

        // Assert
        (await Cache.GetOrSetAsync("list", _ => Task.FromResult("fresh"), token: ct)).ShouldBe("fresh");
    }
}