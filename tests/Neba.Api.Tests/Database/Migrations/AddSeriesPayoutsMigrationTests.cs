using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Series")]
public sealed class AddSeriesPayoutsMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261123183450_AllowOfficialPlacementStage";

    // The test migrates down, so bring the schema back to the latest migration and empty the tables before it.
    public async ValueTask InitializeAsync()
    {
        await using var context = fixture.CreateDbContext();
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        await fixture.ResetAsync();
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "Up should give an existing position its stored position as the computed position")]
    public async Task Up_ShouldBackfillComputedPosition()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seeded = await Configurations.SeriesAdvancementTestData.SeedAsync(fixture);
        await Configurations.SeriesAdvancementTestData.InsertPositionAsync(fixture, seeded, position: "6");

        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var computed = await context.Database
            .SqlQueryRaw<int>("SELECT computed_position AS \"Value\" FROM app.series_positions")
            .SingleAsync(ct);
        computed.ShouldBe(6);
    }
}
