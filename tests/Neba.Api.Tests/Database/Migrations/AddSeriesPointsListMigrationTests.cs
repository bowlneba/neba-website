using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Series")]
public sealed class AddSeriesPointsListMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261127234239_AddSeriesPayouts";

    // The test migrates down, so bring the schema back to the latest migration and empty the tables first.
    public async ValueTask InitializeAsync()
    {
        await using var context = fixture.CreateDbContext();
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        await fixture.ResetAsync();
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Theory(DisplayName = "Up should give a list that already ran the state of the last Qualifying Stage")]
    [InlineData(true, 2, TestDisplayName = "listRan true, expectedStatus 2")]
    [InlineData(false, 0, TestDisplayName = "listRan false, expectedStatus 0")]
    public async Task Up_ShouldCopyTheStageState_WhenTheListAlreadyRan(bool listRan, int expectedStatus)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seeded = await Configurations.SeriesAdvancementTestData.SeedAsync(fixture);

        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);
        await context.Database.ExecuteSqlRawAsync(
            "UPDATE app.series_stages SET status = 2, computed_at_utc = now(), official_at_utc = now() WHERE kind = 1", ct);
        if (listRan)
        {
            await context.Database.ExecuteSqlRawAsync("UPDATE app.series SET backfill_as_of = DATE '2025-06-28'", ct);
        }

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        await using var read = fixture.CreateDbContext();
        var series = await read.Series.AsNoTracking().SingleAsync(s => s.Id == seeded.Series.Id, ct);
        series.PointsListStatus.ShouldBe(StageStatus.FromValue(expectedStatus));
        series.PointsListOfficialAt.HasValue.ShouldBe(listRan);
        series.PointsListTournamentId.ShouldBeNull();
    }
}