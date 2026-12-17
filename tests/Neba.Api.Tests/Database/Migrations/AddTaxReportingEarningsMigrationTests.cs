using System.Data.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.Api.Database;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class AddTaxReportingEarningsMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261209002136_AddBowlerSsns";

    // The tests migrate down, so bring the schema back to the latest migration before each one.
    public async ValueTask InitializeAsync()
    {
        await using var context = fixture.CreateDbContext();
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "Up should add results_recorded_at_utc and create skipped_tournament_results with its key, checks and cascading tournament key")]
    public async Task Up_ShouldAddColumnAndSkippedResultsTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync("20261210001241_AddTaxReportingEarnings", ct);

        // Assert
        var recordedAt = await context.Database
            .SqlQueryRaw<string>(
                "SELECT data_type || ':' || is_nullable AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'tournaments' AND column_name = 'results_recorded_at_utc'")
            .SingleAsync(ct);
        recordedAt.ShouldBe("timestamp with time zone:YES");

        var columns = await context.Database
            .SqlQueryRaw<string>(
                "SELECT column_name AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'skipped_tournament_results' ORDER BY column_name")
            .ToListAsync(ct);
        columns.ShouldBe(["error_code", "legacy_bowler_id", "reason", "row_count", "software_prize_money", "tournament_id"]);

        var keyColumns = await context.Database
            .SqlQueryRaw<string>(
                """
                SELECT k.column_name AS "Value"
                FROM information_schema.table_constraints c
                JOIN information_schema.key_column_usage k ON k.constraint_name = c.constraint_name AND k.table_schema = c.table_schema
                WHERE c.table_schema = 'app' AND c.table_name = 'skipped_tournament_results' AND c.constraint_type = 'PRIMARY KEY'
                ORDER BY k.ordinal_position
                """)
            .ToListAsync(ct);
        keyColumns.ShouldBe(["tournament_id", "legacy_bowler_id"]);

        var checks = await context.Database
            .SqlQueryRaw<string>(
                "SELECT conname AS \"Value\" FROM pg_constraint WHERE conrelid = 'app.skipped_tournament_results'::regclass AND contype = 'c' ORDER BY conname")
            .ToListAsync(ct);
        checks.ShouldBe(["ck_skipped_tournament_results_prize_money_not_negative", "ck_skipped_tournament_results_row_count_positive"]);

        var foreignKey = await context.Database
            .SqlQueryRaw<string>(
                "SELECT conname || ':' || confdeltype::text AS \"Value\" FROM pg_constraint WHERE conrelid = 'app.skipped_tournament_results'::regclass AND contype = 'f'")
            .SingleAsync(ct);
        foreignKey.ShouldBe("fk_skipped_tournament_results_tournaments_tournament_id:c"); // to tournaments only, never bowlers
    }

    [Fact(DisplayName = "Up should create tax_reporting_thresholds with a non-generated year key, both checks, and the 2025 and 2026 rows")]
    public async Task Up_ShouldCreateThresholdsWithSeedRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var rows = await context.Database
            .SqlQueryRaw<string>(
                "SELECT tax_year::text || '=' || amount::text AS \"Value\" FROM financial.tax_reporting_thresholds ORDER BY tax_year")
            .ToListAsync(ct);
        rows.ShouldBe(["2025=600.00", "2026=2000.00"]);

        var keyGenerated = await context.Database
            .SqlQueryRaw<string>(
                "SELECT is_identity || ':' || coalesce(column_default, 'none') AS \"Value\" FROM information_schema.columns WHERE table_schema = 'financial' AND table_name = 'tax_reporting_thresholds' AND column_name = 'tax_year'")
            .SingleAsync(ct);
        keyGenerated.ShouldBe("NO:none");

        var checks = await context.Database
            .SqlQueryRaw<string>(
                "SELECT conname AS \"Value\" FROM pg_constraint WHERE conrelid = 'financial.tax_reporting_thresholds'::regclass AND contype = 'c' ORDER BY conname")
            .ToListAsync(ct);
        checks.ShouldBe(["ck_tax_reporting_thresholds_amount_positive", "ck_tax_reporting_thresholds_tax_year_range"]);
    }

    [Fact(DisplayName = "Up should backfill results_recorded_at_utc only for Completed or Truncated tournaments that have results")]
    public async Task Up_ShouldBackfillOnlyFinishedTournamentsWithResults()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        await context.Database.OpenConnectionAsync(ct);
        await context.Database.ExecuteSqlRawAsync("SET session_replication_role = replica;", ct);
        await InsertTournamentAsync(context, "01JTAXCOMPLETEDRESULTS0000", "completed-with-results", status: 1, withResult: true, ct);
        await InsertTournamentAsync(context, "01JTAXTRUNCATEDRESULTS0000", "truncated-with-results", status: 2, withResult: true, ct);
        await InsertTournamentAsync(context, "01JTAXCOMPLETEDNORESULT000", "completed-no-results", status: 1, withResult: false, ct);
        await InsertTournamentAsync(context, "01JTAXSCHEDULEDRESULTS0000", "scheduled-with-results", status: 0, withResult: true, ct);
        await InsertTournamentAsync(context, "01JTAXCANCELLEDRESULTS0000", "cancelled-with-results", status: 3, withResult: true, ct);
        await context.Database.ExecuteSqlRawAsync("SET session_replication_role = DEFAULT;", ct);
        await context.Database.CloseConnectionAsync();

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var backfilled = await context.Database
            .SqlQueryRaw<string>(
                "SELECT name AS \"Value\" FROM app.tournaments WHERE name LIKE '%-results' AND results_recorded_at_utc IS NOT NULL ORDER BY name")
            .ToListAsync(ct);
        backfilled.ShouldBe(["completed-with-results", "truncated-with-results"]);
    }

    [Fact(DisplayName = "Down then Up should apply again and leave both seed rows")]
    public async Task DownThenUp_ShouldRestoreSeedRows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var seedCount = await context.Database
            .SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM financial.tax_reporting_thresholds")
            .SingleAsync(ct);
        seedCount.ShouldBe(2);
    }

    [Fact(DisplayName = "Down should drop both tables and the results_recorded_at_utc column")]
    public async Task Down_ShouldDropTablesAndColumn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();

        // Act
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Assert
        var tables = await context.Database
            .SqlQueryRaw<int>(
                "SELECT count(*)::int AS \"Value\" FROM information_schema.tables WHERE (table_schema, table_name) IN (('app', 'skipped_tournament_results'), ('financial', 'tax_reporting_thresholds'))")
            .SingleAsync(ct);
        tables.ShouldBe(0);

        var column = await context.Database
            .SqlQueryRaw<int>(
                "SELECT count(*)::int AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = 'tournaments' AND column_name = 'results_recorded_at_utc'")
            .SingleAsync(ct);
        column.ShouldBe(0);
    }

    // Runs on the caller's open connection with foreign keys off (session_replication_role = replica),
    // so neither the season nor the bowler has to exist.
    private static async Task InsertTournamentAsync(
        AppDbContext context, string domainId, string name, int status, bool withResult, CancellationToken ct)
    {
        var connection = context.Database.GetDbConnection();

        await using var insertTournament = connection.CreateCommand();
        insertTournament.CommandText =
            """
            INSERT INTO app.tournaments (
                domain_id, name, season_id, tournament_type, start_date, end_date, stats_eligible,
                title_eligible, entry_fee, neba_added_money, status)
            VALUES (@domainId, @name, '01JSEASONNOTINSERTED00000', 1, '2026-04-01', '2026-04-02', true,
                true, 100, 0, @status)
            RETURNING id;
            """;
        AddParameter(insertTournament, "domainId", domainId);
        AddParameter(insertTournament, "name", name);
        AddParameter(insertTournament, "status", status);
        var tournamentId = (int)(await insertTournament.ExecuteScalarAsync(ct))!;

        if (!withResult)
        {
            return;
        }

        await using var insertResult = connection.CreateCommand();
        insertResult.CommandText =
            """
            INSERT INTO app.tournament_results (domain_id, tournament_id, bowler_id, place, prize_money, points)
            VALUES (@domainId, @tournamentId, '01JBOWLERNOTINSERTED00000', 1, 100, 10);
            """;
        AddParameter(insertResult, "domainId", domainId[..^1] + "R");
        AddParameter(insertResult, "tournamentId", tournamentId);
        await insertResult.ExecuteNonQueryAsync(ct);
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}