using ErrorOr;

using Neba.Api.Features.Series;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.RecomputePointsList;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.RecomputePointsList;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class RecomputePointsListCommandHandlerTests(AppDbContextFixture fixture)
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

    private async Task<int> SeedOfficialListAsync(CancellationToken ct)
    {
        await _context.AdvanceAllAsync(ct);
        var qualifying = _context.Scenario.Stage(1).Id;
        var seeded = await _context.Run().Run.RunWithoutFactsAsync(
            _context.SeriesId, (series, _, now) => series.MakeOfficial(qualifying, series.Version, now), SeriesAdvancement.AdminLockWait, ct);
        seeded.IsError.ShouldBeFalse();
        var listed = await _context.Run().Run.RunWithoutFactsAsync(
            _context.SeriesId, (series, _, now) => series.MakePointsListOfficial(series.Version, now), SeriesAdvancement.AdminLockWait, ct);
        listed.IsError.ShouldBeFalse();

        return (await _context.StoredAsync(ct)).Version;
    }

    [Theory(DisplayName = "HandleAsync should reset an Official point list only when the caller confirms")]
    [InlineData(false, TestDisplayName = "Unconfirmed is refused")]
    [InlineData(true, TestDisplayName = "Confirmed resets to Computed")]
    public async Task HandleAsync_ShouldNeedConfirmation_ToResetAnOfficialList(bool confirm)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var version = await SeedOfficialListAsync(ct);
        var run = _context.Run();

        // Act
        var result = await new RecomputePointsListCommandHandler(run.Run).HandleAsync(
            RecomputePointsListCommandFactory.Create(seriesId: _context.SeriesId, version: version, confirmResetOfficial: confirm), ct);

        // Assert
        result.IsError.ShouldBe(!confirm);
        (await _context.StoredAsync(ct)).PointsListStatus.ShouldBe(confirm ? StageStatus.Computed : StageStatus.Official);
    }

    [Fact(DisplayName = "HandleAsync should return NotFound for an unknown Series")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenSeriesIsUnknown()
    {
        // Arrange
        var unknown = SeriesId.New();
        var (locks, _) = KeyedLockDoubles.Granting(unknown, SeriesAdvancement.AdminLockWait);
        var run = _context.Run(locks: locks);

        // Act
        var result = await new RecomputePointsListCommandHandler(run.Run).HandleAsync(RecomputePointsListCommandFactory.Create(seriesId: unknown, version: 0), TestContext.Current.CancellationToken);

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
        var result = await new RecomputePointsListCommandHandler(run.Run).HandleAsync(RecomputePointsListCommandFactory.Create(seriesId: _context.SeriesId, version: 0), TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.Busy);
        run.Saves.Saves.ShouldBe(0);
    }

#nullable disable
    [Fact(DisplayName = "HandleAsync should throw ArgumentNullException when the command is null")]
    public async Task HandleAsync_ShouldThrow_WhenCommandIsNull()
    {
        // Arrange
        var handler = new RecomputePointsListCommandHandler(_context.Run().Run);

        // Act
        Task Act() => handler.HandleAsync(null, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentNullException>(Act);
    }
#nullable enable
}