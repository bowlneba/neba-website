using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series;
using Neba.Api.Features.Series.CreatePointsListOverride;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.CreatePointsListOverride;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class CreatePointsListOverrideCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AdvancementWriteContext _context = new(fixture);
    private readonly Neba.Api.Database.AppDbContext _db = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await _context.SeedAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _context.DisposeAsync();
        await _db.DisposeAsync();
    }

    private async Task<int> VersionAsync(CancellationToken ct)
        => (await _context.StoredAsync(ct)).Version;

    [Fact(DisplayName = "HandleAsync should add a bowler to the point list and return the pick and Version")]
    public async Task HandleAsync_ShouldAddTheBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var bowler = _context.Scenario.Bowlers[9];
        var command = CreatePointsListOverrideCommandFactory.Create(
            seriesId: _context.SeriesId, bowlerId: bowler, version: await VersionAsync(ct));
        var run = _context.Run();

        // Act
        var result = await new CreatePointsListOverrideCommandHandler(_db, run.Run).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Version.ShouldBe(await VersionAsync(ct));
        (await _context.StoredAsync(ct)).FieldEntries.Where(e => e.IsBackfill).Select(e => e.BowlerId).ShouldBe([bowler]);
    }

    private async Task MarkDeceasedAsync(BowlerId bowlerId, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        var bowler = await db.Bowlers.SingleAsync(b => b.Id == bowlerId, ct);
        bowler.MarkDeceased();
        await db.SaveChangesAsync(ct);
    }

    [Fact(DisplayName = "HandleAsync should return BowlerNotSelectable, take no lock, read no facts and save nothing when an Add names a deceased bowler")]
    public async Task HandleAsync_ShouldRefuseAdd_WhenBowlerIsDeceased()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var bowler = _context.Scenario.Bowlers[9];
        var command = CreatePointsListOverrideCommandFactory.Create(
            seriesId: _context.SeriesId, bowlerId: bowler, version: await VersionAsync(ct));
        await MarkDeceasedAsync(bowler, ct);
        var run = _context.Run(FactsReaderDoubles.Untouched(), KeyedLockDoubles.Untouched(), SeriesCache.Untouched());

        // Act
        var result = await new CreatePointsListOverrideCommandHandler(_db, run.Run).HandleAsync(command, ct);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.BowlerNotSelectable);
        run.Saves.Saves.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should clear a bowler the calculation put on the point list, even a deceased one")]
    public async Task HandleAsync_ShouldClearACalculatedBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = _context.Scenario.Bowlers[9];
        _context.Script.Members = _context.Scenario.Bowlers.Skip(1).ToHashSet(); // the winner is no member: one vacancy
        _context.Script.Backfill = BackfillFactsFactory.Create(
            asOf: _context.Scenario.Qualifier.EndDate, points: [BowlerPointsFactFactory.Create(bowler, 500)]);
        await _context.AdvanceAllAsync(ct);
        (await _context.StoredAsync(ct)).FieldEntries.Where(e => e.IsBackfill).Select(e => e.BowlerId).ShouldBe([bowler]);
        var command = CreatePointsListOverrideCommandFactory.Create(
            seriesId: _context.SeriesId, kind: OverrideKind.Clear, bowlerId: bowler, version: await VersionAsync(ct));
        await MarkDeceasedAsync(bowler, ct); // a Clear still removes a deceased bowler
        var run = _context.Run();

        // Act
        var result = await new CreatePointsListOverrideCommandHandler(_db, run.Run).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await _context.StoredAsync(ct)).FieldEntries.Where(e => e.IsBackfill).ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should refuse a bowler who does not exist and run nothing")]
    public async Task HandleAsync_ShouldRefuseUnknownBowler()
    {
        // Arrange
        var run = _context.Run(FactsReaderDoubles.Untouched(), cache: SeriesCache.Untouched());

        // Act
        var result = await new CreatePointsListOverrideCommandHandler(_db, run.Run).HandleAsync(
            CreatePointsListOverrideCommandFactory.Create(seriesId: _context.SeriesId), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.PointsListBowlerNotFound);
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
        var result = await new CreatePointsListOverrideCommandHandler(_db, run.Run).HandleAsync(CreatePointsListOverrideCommandFactory.Create(seriesId: unknown, bowlerId: _context.Scenario.Bowlers[9], version: 0), TestContext.Current.CancellationToken);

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
        var result = await new CreatePointsListOverrideCommandHandler(_db, run.Run).HandleAsync(CreatePointsListOverrideCommandFactory.Create(seriesId: _context.SeriesId, bowlerId: _context.Scenario.Bowlers[9], version: 0), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.Busy);
        run.Saves.Saves.ShouldBe(0);
    }

#nullable disable
    [Fact(DisplayName = "HandleAsync should throw ArgumentNullException when the command is null")]
    public async Task HandleAsync_ShouldThrow_WhenCommandIsNull()
    {
        // Arrange
        var handler = new CreatePointsListOverrideCommandHandler(_db, _context.Run().Run);

        // Act
        Task Act() => handler.HandleAsync(null, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentNullException>(Act);
    }
#nullable enable
}