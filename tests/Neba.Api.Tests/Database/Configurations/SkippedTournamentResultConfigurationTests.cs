using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("Tournaments")]
[Collection<AppDbContextFixture>]
public sealed class SkippedTournamentResultConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private Season _season = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _season = SeasonFactory.Create();

        await using var context = fixture.CreateDbContext();
        await context.Seasons.AddAsync(_season, TestContext.Current.CancellationToken);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private async Task<Tournament> SaveTournamentAsync(IReadOnlyCollection<SkippedResultDefinition>? skipped, CancellationToken ct)
    {
        var tournament = TournamentFactory.Create(
            seasonId: _season.Id, status: TournamentStatus.Completed, skippedResults: skipped);

        await using var context = fixture.CreateDbContext();
        await context.Tournaments.AddAsync(tournament, ct);
        await context.SaveChangesAsync(ct);

        return tournament;
    }

    private async Task<int> ExecuteAsync(string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync(ct);
#pragma warning disable CA2100 // Every caller passes a constant from this file; values go in parameters
        await using var command = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await command.ExecuteNonQueryAsync(ct);
    }

    private async Task<int> InsertSkippedAsync(int rowCount, decimal prizeMoney, string? errorCode, CancellationToken ct)
        => await ExecuteAsync(
            """
            INSERT INTO app.skipped_tournament_results (tournament_id, legacy_bowler_id, reason, row_count, software_prize_money, error_code)
            SELECT id, 900001, 3, @rowCount, @prizeMoney, @errorCode FROM app.tournaments LIMIT 1
            """,
            ct,
            ("rowCount", rowCount),
            ("prizeMoney", prizeMoney),
            ("errorCode", (object?)errorCode ?? DBNull.Value));

    [Fact(DisplayName = "A tournament's skipped results should round trip with every column")]
    public async Task SkippedResults_ShouldRoundTrip_WithEveryColumn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var definitions = new[]
        {
            SkippedResultDefinitionFactory.Create(legacyBowlerId: 200_001, softwarePrizeMoney: 125.50m),
            SkippedResultDefinitionFactory.Create(
                legacyBowlerId: 200_002, bowlerId: Neba.Api.Features.Bowlers.Domain.BowlerId.New(),
                reason: SkippedResultReason.Rejected, rowCount: 1, softwarePrizeMoney: 0m, errorCode: "TournamentResult.Place.Invalid"),
            SkippedResultDefinitionFactory.Create(
                legacyBowlerId: 200_003, bowlerId: Neba.Api.Features.Bowlers.Domain.BowlerId.New(),
                reason: SkippedResultReason.DuplicateRows, rowCount: 3, softwarePrizeMoney: 800m)
        };
        var saved = await SaveTournamentAsync(definitions, ct);

        // Act
        await using var context = fixture.CreateDbContext();
        var loaded = await context.Tournaments.AsNoTracking().Include(t => t.SkippedResults).SingleAsync(t => t.Id == saved.Id, ct);

        // Assert
        loaded.SkippedResults.Count.ShouldBe(3);
        foreach (var expected in definitions)
        {
            var row = loaded.SkippedResults.Single(s => s.LegacyBowlerId == expected.LegacyBowlerId);
            row.Reason.ShouldBe(expected.Reason);
            row.RowCount.ShouldBe(expected.RowCount);
            row.SoftwarePrizeMoney.ShouldBe(expected.SoftwarePrizeMoney);
            row.ErrorCode.ShouldBe(expected.ErrorCode);
        }
    }

    [Fact(DisplayName = "The key should be the tournament and the legacy bowler id")]
    public async Task Key_ShouldBeTournamentAndLegacyBowlerId()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SaveTournamentAsync([SkippedResultDefinitionFactory.Create(legacyBowlerId: 900_001)], ct);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => InsertSkippedAsync(1, 10m, "X.Y", ct));

        // Assert
        exception.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
    }

    [Theory(DisplayName = "The database should refuse a row count of zero or less")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public async Task Database_ShouldRefuseRowCount_WhenNotPositive(int rowCount)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SaveTournamentAsync(null, ct);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => InsertSkippedAsync(rowCount, 10m, "X.Y", ct));

        // Assert
        exception.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        exception.ConstraintName.ShouldBe("ck_skipped_tournament_results_row_count_positive");
    }

    [Fact(DisplayName = "The database should refuse negative Software prize money")]
    public async Task Database_ShouldRefusePrizeMoney_WhenNegative()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SaveTournamentAsync(null, ct);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => InsertSkippedAsync(1, -0.01m, "X.Y", ct));

        // Assert
        exception.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
        exception.ConstraintName.ShouldBe("ck_skipped_tournament_results_prize_money_not_negative");
    }

    [Fact(DisplayName = "The database should refuse an error code longer than 100 characters")]
    public async Task Database_ShouldRefuseErrorCode_WhenTooLong()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SaveTournamentAsync(null, ct);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => InsertSkippedAsync(1, 10m, new string('x', 101), ct));

        // Assert
        exception.SqlState.ShouldBe(PostgresErrorCodes.StringDataRightTruncation);
    }

    [Fact(DisplayName = "Deleting a tournament should delete its skipped results")]
    public async Task DeletingTournament_ShouldDeleteSkippedResults()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var saved = await SaveTournamentAsync(SkippedResultDefinitionFactory.Bogus(2), ct);
        await using var context = fixture.CreateDbContext();
        var tracked = await context.Tournaments.SingleAsync(t => t.Id == saved.Id, ct);

        // Act
        context.Tournaments.Remove(tracked);
        await context.SaveChangesAsync(ct);

        // Assert
        var remaining = await context.Database
            .SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM app.skipped_tournament_results")
            .SingleAsync(ct);
        remaining.ShouldBe(0);
    }
}