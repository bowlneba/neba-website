using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.BowlingCenters.SaveBowlingCenterLanes;

[IntegrationTest]
[Component("BowlingCenters")]
public sealed class SaveBowlingCenterLanesCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();
    private readonly FakeLogger<SaveBowlingCenterLanesCommandHandler> _logger = new();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private async Task<BowlingCenter> SeedAsync(BowlingCenter? center = null)
    {
        center ??= BowlingCenterFactory.Create();
        await _dbContext.BowlingCenters.AddAsync(center, TestContext.Current.CancellationToken);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return center;
    }

    private async Task<BowlingCenter> ReadAsync()
    {
        await using var context = fixture.CreateDbContext();
        return await context.BowlingCenters
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task<IEnumerable<(int, int)>> ReadRangesAsync()
        => (await ReadAsync()).Lanes.Ranges.OrderBy(range => range.StartLane).Select(range => (range.StartLane, range.EndLane));

    private async Task<ErrorOr<Updated>> HandleAsync(SaveBowlingCenterLanesCommand command, params IInterceptor[] interceptors)
    {
        await using var context = fixture.CreateDbContext(interceptors);
        var handler = new SaveBowlingCenterLanesCommandHandler(context, _logger);

        return await handler.HandleAsync(command, TestContext.Current.CancellationToken);
    }

    private static SaveBowlingCenterLanesCommand Command(uint version, params (int Start, int End)[] ranges)
        => SaveBowlingCenterLanesCommandFactory.Create(
            version: version,
            ranges: [.. ranges.Select(range => SaveBowlingCenterLanesCommandRangeFactory.Create(range.Start, range.End))]);

    [Theory(DisplayName = "The saved ranges should replace the stored ones")]
    [InlineData(BowlingCenterStatusValue.Open, TestDisplayName = "Open center")]
    [InlineData(BowlingCenterStatusValue.Closed, TestDisplayName = "Closed center")]
    public async Task HandleAsync_ShouldReplaceRanges(BowlingCenterStatusValue status)
    {
        // Arrange
        var center = await SeedAsync(BowlingCenterFactory.Create(
            status: status == BowlingCenterStatusValue.Open ? BowlingCenterStatus.Open : BowlingCenterStatus.Closed));

        // Act
        var result = await HandleAsync(Command(center.Version, (13, 24)));

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadRangesAsync()).ShouldBe([(13, 24)]);
    }

    public enum BowlingCenterStatusValue
    {
        Open,
        Closed
    }

    [Fact(DisplayName = "A gap should be saved as two ranges, with the first lane kept")]
    public async Task HandleAsync_ShouldAddGap()
    {
        // Arrange
        var center = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(center.Version, (1, 4), (7, 10)));

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadRangesAsync()).ShouldBe([(1, 4), (7, 10)]);
    }

    [Fact(DisplayName = "A range left as it was should stay when another one changes")]
    public async Task HandleAsync_ShouldKeepUnchangedRange()
    {
        // Arrange
        var center = await SeedAsync();
        await HandleAsync(Command(center.Version, (1, 4), (7, 10)));
        var version = (await ReadAsync()).Version;

        // Act
        var result = await HandleAsync(Command(version, (1, 4), (9, 20)));

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadRangesAsync()).ShouldBe([(1, 4), (9, 20)]);
    }

    [Fact(DisplayName = "A stored range that breaks a rule should load and be saved as a valid one")]
    public async Task HandleAsync_ShouldReplaceInvalidStoredRange()
    {
        // Arrange
        await SeedAsync();
        await _dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE app.bowling_center_lanes SET end_lane = 3", TestContext.Current.CancellationToken);
        var version = (await ReadAsync()).Version;

        // Act
        var result = await HandleAsync(Command(version, (1, 2)));

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadRangesAsync()).ShouldBe([(1, 2)]);
    }

    [Fact(DisplayName = "A center with no range rows should get lanes")]
    public async Task HandleAsync_ShouldAddLanes_WhenCenterHasNone()
    {
        // Arrange
        await SeedAsync();
        await _dbContext.Database.ExecuteSqlRawAsync(
            "DELETE FROM app.bowling_center_lanes", TestContext.Current.CancellationToken);
        var version = (await ReadAsync()).Version;

        // Act
        var result = await HandleAsync(Command(version, (1, 8)));

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadRangesAsync()).ShouldBe([(1, 8)]);
    }

    [Fact(DisplayName = "An old version should be refused and write nothing")]
    public async Task HandleAsync_ShouldReturnConflict_WhenVersionIsStale()
    {
        // Arrange
        var center = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(center.Version + 1, (1, 2)));

        // Assert
        result.FirstError.ShouldBe(BowlingCenterErrors.LanesConcurrentChange);
        (await ReadRangesAsync()).ShouldBe([(1, 10)]);
    }

    [Fact(DisplayName = "A second lane save from the same read should be refused")]
    public async Task HandleAsync_ShouldReturnConflict_OnSecondSaveFromOneRead()
    {
        // Arrange
        var center = await SeedAsync();
        var version = center.Version;
        var first = await HandleAsync(Command(version, (1, 20)));

        // Act
        var second = await HandleAsync(Command(version, (1, 30)));

        // Assert
        first.IsError.ShouldBeFalse();
        second.FirstError.ShouldBe(BowlingCenterErrors.LanesConcurrentChange);
        (await ReadRangesAsync()).ShouldBe([(1, 20)]);
    }

    [Fact(DisplayName = "A change between the load and the save should be logged and refused")]
    public async Task HandleAsync_ShouldReturnConflict_WhenRowChangesDuringSave()
    {
        // Arrange
        var center = await SeedAsync();
        var otherChange = new ChangeCenterBeforeSave(fixture);

        // Act
        var result = await HandleAsync(Command(center.Version, (1, 2)), otherChange);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("changed while its lanes were being saved");
        result.FirstError.ShouldBe(BowlingCenterErrors.LanesConcurrentChange);
        (await ReadRangesAsync()).ShouldBe([(1, 10)]);
    }

    [Fact(DisplayName = "A save that collides on a new range's key should be refused, not fail")]
    public async Task HandleAsync_ShouldReturnConflict_WhenRangeKeyCollides()
    {
        // Arrange
        var center = await SeedAsync();
        var otherInsert = new InsertRangeBeforeSave(fixture);

        // Act
        var result = await HandleAsync(Command(center.Version, (1, 10), (13, 20)), otherInsert);

        // Assert
        result.FirstError.ShouldBe(BowlingCenterErrors.LanesConcurrentChange);
    }

    [Fact(DisplayName = "A change of pin fall type alone should be saved")]
    public async Task HandleAsync_ShouldSavePinFallType()
    {
        // Arrange
        var center = await SeedAsync();
        var command = SaveBowlingCenterLanesCommandFactory.Create(
            version: center.Version,
            ranges: [SaveBowlingCenterLanesCommandRangeFactory.Create(pinFallType: PinFallType.StringPin.Value)]);

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadAsync()).Lanes.Ranges.ShouldHaveSingleItem().PinFallType.ShouldBe(PinFallType.StringPin);
    }

    [Fact(DisplayName = "An unchanged set should succeed and leave the version alone")]
    public async Task HandleAsync_ShouldWriteNothing_WhenSetIsUnchanged()
    {
        // Arrange
        var center = await SeedAsync();
        var version = center.Version;

        // Act
        var result = await HandleAsync(Command(version, (1, 10)));

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadAsync()).Version.ShouldBe(version);
    }

    [Fact(DisplayName = "A bad range should be refused and write nothing")]
    public async Task HandleAsync_ShouldRefuseBadRange()
    {
        // Arrange
        var center = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(center.Version, (2, 10), (13, 19)));

        // Assert
        result.Errors.Select(error => error.Code).ShouldBe(
            ["LaneRange.StartLane.MustBeOdd", "LaneRange.EndLane.MustBeEven"]);
        (await ReadRangesAsync()).ShouldBe([(1, 10)]);
    }

    [Fact(DisplayName = "Overlapping ranges should be refused and write nothing")]
    public async Task HandleAsync_ShouldRefuseOverlap()
    {
        // Arrange
        var center = await SeedAsync();

        // Act
        var result = await HandleAsync(Command(center.Version, (1, 10), (9, 20)));

        // Assert
        result.FirstError.Code.ShouldBe("LaneConfiguration.Ranges.Overlapping");
        (await ReadRangesAsync()).ShouldBe([(1, 10)]);
    }

    [Fact(DisplayName = "An unknown center should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange

        // Act
        var result = await HandleAsync(SaveBowlingCenterLanesCommandFactory.Create(certificationNumber: "99999"));

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    private sealed class InsertRangeBeforeSave(AppDbContextFixture fixture) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await using var other = fixture.CreateDbContext();
            await other.Database.ExecuteSqlRawAsync(
                "INSERT INTO app.bowling_center_lanes (bowling_center_id, start_lane, end_lane, pin_fall_type) " +
                "SELECT id, 13, 14, 'FF' FROM app.bowling_centers", cancellationToken);
            return result;
        }
    }

    private sealed class ChangeCenterBeforeSave(AppDbContextFixture fixture) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await using var other = fixture.CreateDbContext();
            await other.Database.ExecuteSqlRawAsync("UPDATE app.bowling_centers SET name = 'Renamed'", cancellationToken);
            return result;
        }
    }
}