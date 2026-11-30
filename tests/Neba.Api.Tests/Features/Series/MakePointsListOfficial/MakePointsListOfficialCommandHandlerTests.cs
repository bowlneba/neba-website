using ErrorOr;

using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.MakePointsListOfficial;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.MakePointsListOfficial;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class MakePointsListOfficialCommandHandlerTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "HandleAsync should mark a computed point list Official")]
    public async Task HandleAsync_ShouldMarkTheListOfficial()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var qualifying = _context.Scenario.Stage(1).Id;
        var seeded = await _context.Run().Run.RunWithoutFactsAsync(
            _context.SeriesId, (series, _, now) => series.MakeOfficial(qualifying, series.Version, now), SeriesAdvancement.AdminLockWait, ct);
        seeded.IsError.ShouldBeFalse();
        var version = (await _context.StoredAsync(ct)).Version;
        var run = _context.Run(FactsReaderDoubles.Untouched());

        // Act
        var result = await new MakePointsListOfficialCommandHandler(run.Run).HandleAsync(
            MakePointsListOfficialCommandFactory.Create(seriesId: _context.SeriesId, version: version), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await _context.StoredAsync(ct)).PointsListStatus.ShouldBe(StageStatus.Official);
    }

    [Fact(DisplayName = "HandleAsync should refuse while a Qualifying tournament is not Official")]
    public async Task HandleAsync_ShouldRefuse_WhenQualifyingIsNotOfficial()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _context.AdvanceAllAsync(ct);
        var version = (await _context.StoredAsync(ct)).Version;
        var run = _context.Run(FactsReaderDoubles.Untouched(), cache: SeriesCache.Untouched());

        // Act
        var result = await new MakePointsListOfficialCommandHandler(run.Run).HandleAsync(
            MakePointsListOfficialCommandFactory.Create(seriesId: _context.SeriesId, version: version), ct);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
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
        var result = await new MakePointsListOfficialCommandHandler(run.Run).HandleAsync(MakePointsListOfficialCommandFactory.Create(seriesId: unknown, version: 0), TestContext.Current.CancellationToken);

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
        var result = await new MakePointsListOfficialCommandHandler(run.Run).HandleAsync(MakePointsListOfficialCommandFactory.Create(seriesId: _context.SeriesId, version: 0), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.Busy);
        run.Saves.Saves.ShouldBe(0);
    }

#nullable disable
    [Fact(DisplayName = "HandleAsync should throw ArgumentNullException when the command is null")]
    public async Task HandleAsync_ShouldThrow_WhenCommandIsNull()
    {
        // Arrange
        var handler = new MakePointsListOfficialCommandHandler(_context.Run().Run);

        // Act
        Task Act() => handler.HandleAsync(null, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentNullException>(Act);
    }
#nullable enable
}