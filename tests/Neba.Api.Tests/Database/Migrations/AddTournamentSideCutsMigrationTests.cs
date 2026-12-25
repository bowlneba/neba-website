using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class AddTournamentSideCutsMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261224175626_AddFines";

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "Up should put the three side cuts in display order")]
    public async Task Up_ShouldSetDisplayOrder()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO app.side_cuts (domain_id, name, color_indicator, logical_operator, active) VALUES "
            + "('01MAJNHX00000000000000000A', 'Senior', 0, 'And', true), "
            + "('01MAJNHX00000000000000000B', 'Super Senior', 0, 'And', true), "
            + "('01MAJNHX00000000000000000C', 'Women', 0, 'And', true)",
            ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var names = await context.Database
            .SqlQueryRaw<string>("SELECT name AS \"Value\" FROM app.side_cuts ORDER BY display_order")
            .ToListAsync(ct);
        names.ShouldBe(["Women", "Super Senior", "Senior"]);
    }

    [Fact(DisplayName = "Up should create the table's columns in reading order")]
    public async Task Up_ShouldOrderColumns()
    {
        // Arrange
        await using var context = fixture.CreateDbContext();

        // Act
        var columns = await context.Database
            .SqlQueryRaw<string>("SELECT column_name AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'tournament_side_cuts' ORDER BY ordinal_position")
            .ToListAsync(TestContext.Current.CancellationToken);

        // Assert
        columns.ShouldBe(["tournament_id", "side_cut_id", "priority", "ratio"]);
    }
}
