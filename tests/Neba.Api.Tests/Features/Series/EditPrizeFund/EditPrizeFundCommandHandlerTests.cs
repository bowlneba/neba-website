using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Caching;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.EditPrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Features.Series.EditPrizeFund;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class EditPrizeFundCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);
    private readonly FakeLogger<EditPrizeFundCommandHandler> _logger = new();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await _context.SeedAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _context.DisposeAsync();
    }

    private async Task<SeriesAggregate> StoredFundAsync(CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await db.Series.AsNoTracking()
            .Include(series => series.PrizeFund)
            .SingleAsync(series => series.Id == _context.SeriesId, ct);
    }

    private EditPrizeFundCommand Command(int version, params (int Position, decimal Amount)[] rows)
        => EditPrizeFundCommandFactory.Create(
            _context.SeriesId,
            version,
            [.. rows.Select(row => SeriesPrizeDefinitionFactory.Create(row.Position, row.Amount))]);

    [Fact(DisplayName = "HandleAsync should lock the Series, read no facts, save the fund, evict the public read but not season stats, and log the row count")]
    public async Task HandleAsync_ShouldSaveFund()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var version = (await StoredFundAsync(ct)).Version;
        var (locks, handle) = KeyedLockDoubles.Granting(_context.SeriesId, SeriesAdvancement.AdminLockWait);
        var cache = SeriesCache.Evicting();
        var run = _context.Run(FactsReaderDoubles.Untouched(), locks, cache);
        var handler = new EditPrizeFundCommandHandler(run.Run, _logger);

        // Act
        var result = await handler.HandleAsync(Command(version, (1, 500m), (2, 250.50m)), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        handle.Verify(h => h.Dispose(), Times.Once);
        cache.Verify(c => c.RemoveByTagAsync(CacheDescriptors.Series.Tag, null, CancellationToken.None), Times.Once);
        cache.Invocations.Count.ShouldBe(1);
        var stored = await StoredFundAsync(ct);
        stored.Version.ShouldBe(version + 1);
        stored.PrizeFund.Select(prize => (prize.Position, prize.Amount)).ShouldBe([(1, 500m), (2, 250.50m)], ignoreOrder: true);
        _logger.Collector.GetSnapshot().ShouldContain(record => record.Message.Contains("2 row(s)", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "HandleAsync should update, add and delete rows of a stored fund in one save")]
    public async Task HandleAsync_ShouldSyncStoredFund()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var version = (await StoredFundAsync(ct)).Version;
        var first = new EditPrizeFundCommandHandler(_context.Run(cache: SeriesCache.Evicting()).Run, _logger);
        (await first.HandleAsync(Command(version, (1, 500m), (2, 300m)), ct)).IsError.ShouldBeFalse();
        var handler = new EditPrizeFundCommandHandler(_context.Run(cache: SeriesCache.Evicting()).Run, _logger);

        // Act
        var result = await handler.HandleAsync(Command(version + 1, (1, 600m), (3, 100m)), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await StoredFundAsync(ct)).PrizeFund.Select(prize => (prize.Position, prize.Amount))
            .ShouldBe([(1, 600m), (3, 100m)], ignoreOrder: true);
    }

    [Fact(DisplayName = "HandleAsync should write and log nothing when the fund is unchanged")]
    public async Task HandleAsync_ShouldWriteNothing_WhenUnchanged()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var version = (await StoredFundAsync(ct)).Version;
        var run = _context.Run(cache: SeriesCache.Untouched());
        var handler = new EditPrizeFundCommandHandler(run.Run, _logger);

        // Act
        var result = await handler.HandleAsync(Command(version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        run.Saves.Saves.ShouldBe(0);
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should return the version conflict and save nothing for a stale Version")]
    public async Task HandleAsync_ShouldReturnVersionConflict_WhenStale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var version = (await StoredFundAsync(ct)).Version;
        var run = _context.Run(cache: SeriesCache.Untouched());
        var handler = new EditPrizeFundCommandHandler(run.Run, _logger);

        // Act
        var result = await handler.HandleAsync(Command(version + 5, (1, 500m)), ct);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should return NotFound for an unknown Series")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenSeriesIsUnknown()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var unknown = SeriesId.New();
        var (locks, _) = KeyedLockDoubles.Granting(unknown, SeriesAdvancement.AdminLockWait);
        var handler = new EditPrizeFundCommandHandler(_context.Run(locks: locks).Run, _logger);

        // Act
        var result = await handler.HandleAsync(EditPrizeFundCommandFactory.Create(unknown), ct);

        // Assert
        result.FirstError.Code.ShouldBe("Series.NotFound");
    }
}