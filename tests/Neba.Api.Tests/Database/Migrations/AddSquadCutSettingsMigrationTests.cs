using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Tournaments")]
public sealed class AddSquadCutSettingsMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261225190103_AddTournamentSideCuts";

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(DisplayName = "Up should give the three side cuts their abbreviations")]
    public async Task Up_ShouldFillAbbreviations()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO app.side_cuts (domain_id, name, color_indicator, logical_operator, active, display_order) VALUES "
            + "('01MAJNHX00000000000000000A', 'Senior', 0, 'And', true, 3), "
            + "('01MAJNHX00000000000000000B', 'Super Senior', 0, 'And', true, 2), "
            + "('01MAJNHX00000000000000000C', 'Women', 0, 'And', true, 1)",
            ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var abbreviations = await context.Database
            .SqlQueryRaw<string>("SELECT abbreviation AS \"Value\" FROM app.side_cuts ORDER BY display_order")
            .ToListAsync(ct);
        abbreviations.ShouldBe(["W", "SS", "SR"]);
    }

    [Theory(DisplayName = "Squad settings below 1 should be refused by the database")]
    [InlineData("games_per_squad", "ck_tournaments_games_per_squad", TestDisplayName = "games per squad")]
    [InlineData("squad_cut_ratio", "ck_tournaments_squad_cut_ratio", TestDisplayName = "squad cut ratio")]
    public async Task Constraints_ShouldRejectZero(string column, string constraint)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        context.Tournaments.Add(TournamentFactory.Create(
            startDate: season.StartDate, endDate: season.StartDate, seasonId: season.Id));
        await context.SaveChangesAsync(ct);
#pragma warning disable EF1002 // the column name is a constant from the test data
        Task<int> Update() => context.Database.ExecuteSqlRawAsync($"UPDATE app.tournaments SET {column} = 0", ct);
#pragma warning restore EF1002

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(Update);

        // Assert
        exception.ConstraintName.ShouldBe(constraint);
    }
}