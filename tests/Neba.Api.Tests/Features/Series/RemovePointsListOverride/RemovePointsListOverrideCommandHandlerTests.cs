using ErrorOr;

using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.RemovePointsListOverride;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.RemovePointsListOverride;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class RemovePointsListOverrideCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);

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

    [Fact(DisplayName = "HandleAsync should remove the pick and its place on the list")]
    public async Task HandleAsync_ShouldRemoveThePick()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var bowler = _context.Scenario.Bowlers[9];
        var added = await _context.Run().Run.RunAsync(
            _context.SeriesId,
            (series, facts, now) => series.AddToPointsList(bowler, 300, "Seeded.", "seed", series.Version, facts, now),
            SeriesAdvancement.AdminLockWait,
            ct);
        added.IsError.ShouldBeFalse();
        var run = _context.Run();

        // Act
        var result = await new RemovePointsListOverrideCommandHandler(run.Run).HandleAsync(
            RemovePointsListOverrideCommandFactory.Create(
                seriesId: _context.SeriesId, overrideId: added.Value.PointsListOverrideId, version: added.Value.Version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await _context.StoredAsync(ct)).FieldEntries.Select(e => e.BowlerId).ShouldNotContain(bowler);
    }

    [Fact(DisplayName = "HandleAsync should return Deleted and write nothing for a pick that is already gone, even with a stale Version")]
    public async Task HandleAsync_ShouldReturnDeleted_WhenPickIsMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var run = _context.Run(cache: SeriesCache.Untouched());

        // Act
        var result = await new RemovePointsListOverrideCommandHandler(run.Run).HandleAsync(
            RemovePointsListOverrideCommandFactory.Create(seriesId: _context.SeriesId, version: 999), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should return NotFound for an unknown Series")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenSeriesIsUnknown()
    {
        // Arrange
        var unknown = SeriesId.New();
        var (locks, _) = KeyedLockDoubles.Granting(unknown, SeriesAdvancement.AdminLockWait);
        var run = _context.Run(locks: locks);

        // Act
        var result = await new RemovePointsListOverrideCommandHandler(run.Run).HandleAsync(RemovePointsListOverrideCommandFactory.Create(seriesId: unknown, version: 0), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync should return Busy and write nothing when the lock times out")]
    public async Task HandleAsync_ShouldReturnBusy_WhenLockTimesOut()
    {
        // Arrange
        await _context.AdvanceAllAsync(TestContext.Current.CancellationToken);
        var locks = KeyedLockDoubles.Refusing(_context.SeriesId, SeriesAdvancement.AdminLockWait);
        var run = _context.Run(FactsReaderDoubles.Untouched(), locks, SeriesCache.Untouched());

        // Act
        var result = await new RemovePointsListOverrideCommandHandler(run.Run).HandleAsync(RemovePointsListOverrideCommandFactory.Create(seriesId: _context.SeriesId, version: 0), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.Busy);
        run.Saves.Saves.ShouldBe(0);
    }

#nullable disable
    [Fact(DisplayName = "HandleAsync should throw ArgumentNullException when the command is null")]
    public async Task HandleAsync_ShouldThrow_WhenCommandIsNull()
    {
        // Arrange
        var handler = new RemovePointsListOverrideCommandHandler(_context.Run().Run);

        // Act
        Task Act() => handler.HandleAsync(null, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentNullException>(Act);
    }
#nullable enable
}