using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.GetPrizeFund;
using Neba.Api.Tests.Database.Configurations;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Series.GetPrizeFund;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class GetPrizeFundQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _readContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _readContext.DisposeAsync();
    }

    private Task<ErrorOr.ErrorOr<PrizeFundDto>> ReadAsync(SeriesId seriesId)
        => new GetPrizeFundQueryHandler(_readContext).HandleAsync(
            new GetPrizeFundQuery { SeriesId = seriesId }, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "HandleAsync should offer the last Survivor Stage's advancing count and no rows before the Placement Round computes")]
    public async Task HandleAsync_ShouldOfferSurvivorCount_BeforePositionsExist()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);

        // Act
        var result = await ReadAsync(seeded.Series.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Version.ShouldBe(seeded.Series.Version);
        result.Value.ExpectedPositionCount.ShouldBe(20);
        result.Value.FinalistCount.ShouldBeNull();
        result.Value.Positions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync should list, in position order, each position with an amount or a payout, and offer one row per Series Position")]
    public async Task HandleAsync_ShouldListAmountsAndPayouts()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPositionAsync(fixture, seeded);
        await SeriesAdvancementTestData.InsertPrizeAsync(fixture, seeded, position: "2", amount: "250.00");
        await SeriesAdvancementTestData.InsertPrizeAsync(fixture, seeded, position: "1", amount: "500.00");
        await SeriesAdvancementTestData.InsertPayoutAsync(fixture, seeded, position: "3", amount: "175.25");

        // Act
        var result = await ReadAsync(seeded.Series.Id);

        // Assert
        result.Value.ExpectedPositionCount.ShouldBe(1);
        var rows = result.Value.Positions;
        rows.Select(row => (row.Position, row.Amount)).ShouldBe([(1, 500m), (2, 250m), (3, null)]);
        rows[0].Payout.ShouldBeNull();
        rows[2].Payout!.BowlerId.ShouldBe(seeded.Bowler.Id);
        rows[2].Payout!.BowlerName.ShouldBe(seeded.Bowler.Name.ToDisplayName());
        rows[2].Payout!.Amount.ShouldBe(175.25m);
    }

    [Fact(DisplayName = "HandleAsync should return NotFound for an unknown Series")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenSeriesIsUnknown()
    {
        // Arrange
        var unknown = SeriesId.New();

        // Act
        var result = await ReadAsync(unknown);

        // Assert
        result.FirstError.Code.ShouldBe("Series.NotFound");
    }
}
