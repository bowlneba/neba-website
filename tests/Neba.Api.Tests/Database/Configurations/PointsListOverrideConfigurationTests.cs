using Microsoft.EntityFrameworkCore;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class PointsListOverrideConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "A point list pick should round-trip through the Series")]
    public async Task RoundTrip_ShouldPersistThePick()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPointsListOverrideAsync(fixture, seeded, points: "412");

        // Act
        await using var read = fixture.CreateDbContext();
        var loaded = await read.Series.AsNoTracking().Include(s => s.PointsListOverrides)
            .SingleAsync(TestContext.Current.CancellationToken);

        // Assert
        var pick = loaded.PointsListOverrides.Single();
        pick.BowlerId.ShouldBe(seeded.Bowler.Id);
        pick.Points.ShouldBe(412);
        pick.Applied.ShouldBeTrue();
    }

    [Fact(DisplayName = "Points of zero should be rejected")]
    public async Task Insert_ShouldReject_WhenPointsAreZero()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);

        // Act
        var sqlState = await SeriesAdvancementTestData.SqlStateOfAsync(
            () => SeriesAdvancementTestData.InsertPointsListOverrideAsync(fixture, seeded, points: "0"));

        // Assert
        sqlState.ShouldBe("23514");
    }

    [Fact(DisplayName = "A bowler should have one pick per Series")]
    public async Task Insert_ShouldReject_WhenBowlerAlreadyHasAPick()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPointsListOverrideAsync(fixture, seeded);

        // Act
        var sqlState = await SeriesAdvancementTestData.SqlStateOfAsync(
            () => SeriesAdvancementTestData.InsertPointsListOverrideAsync(fixture, seeded, points: "NULL", kind: 2));

        // Assert
        sqlState.ShouldBe("23505");
    }

    [Fact(DisplayName = "Deleting a Series should delete its point list picks")]
    public async Task DeleteSeries_ShouldCascadeToPicks()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPointsListOverrideAsync(fixture, seeded);

        // Act
        await SeriesAdvancementTestData.ExecuteSqlAsync(fixture, "DELETE FROM app.series");

        // Assert
        (await SeriesAdvancementTestData.CountAsync(fixture, "series_points_list_overrides")).ShouldBe(0);
    }

    [Fact(DisplayName = "Deleting a bowler with a point list pick should be refused")]
    public async Task DeleteBowler_ShouldBeRefused()
    {
        // Arrange
        var seeded = await SeriesAdvancementTestData.SeedAsync(fixture);
        await SeriesAdvancementTestData.InsertPointsListOverrideAsync(fixture, seeded);

        // Act
        var sqlState = await SeriesAdvancementTestData.SqlStateOfAsync(
            () => SeriesAdvancementTestData.ExecuteSqlAsync(fixture, "DELETE FROM app.bowlers"));

        // Assert
        sqlState.ShouldNotBeNull();
        sqlState.ShouldStartWith("23");
    }
}