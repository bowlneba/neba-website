using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.Api.Database;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class AddTaxPayMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261217154036_AddSkippedResultScholarship";

    private const string InsertAmount =
        "INSERT INTO financial.tax_pay_amounts (domain_id, bowler_id, tax_year, amount, entry_count_when_set, entered_by, entered_by_name, entered_at_utc) " +
        "VALUES ({0}, {1}, {2}, {3}, {4}, 'id', 'name', now())";

    // The tests migrate down, so bring the schema back to the latest migration before each one.
    public async ValueTask InitializeAsync()
    {
        await using var context = fixture.CreateDbContext();
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "Up should create the three pay tables with ordered columns, and Down should drop them")]
    public async Task Up_ShouldCreateTables_AndDownShouldDropThem()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);
        var before = await CountTablesAsync(context, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);
        var amounts = await ColumnsAsync(context, "tax_pay_amounts", ct);
        var changes = await ColumnsAsync(context, "tax_pay_amount_changes", ct);
        var years = await ColumnsAsync(context, "tax_pay_years", ct);
        var deleteRules = await context.Database.SqlQueryRaw<string>(
            """
            SELECT conrelid::regclass::text || ':' || confdeltype::text AS "Value" FROM pg_constraint
            WHERE contype = 'f' AND conrelid::regclass::text LIKE 'financial.tax_pay%'
            """).ToListAsync(ct);
        await migrator.MigrateAsync(PreviousMigration, ct);
        var afterDown = await CountTablesAsync(context, ct);

        // Assert
        before.ShouldBe(0);
        amounts.ShouldBe(["id", "domain_id", "bowler_id", "tax_year", "amount", "entry_count_when_set", "entered_by", "entered_by_name", "entered_at_utc"]);
        changes.ShouldBe(["id", "bowler_id", "tax_year", "old_amount", "new_amount", "entry_count", "changed_by", "changed_by_name", "changed_at_utc"]);
        years.ShouldBe(["tax_year", "completed_by", "completed_by_name", "completed_at_utc"]);
        deleteRules.ShouldBe(["financial.tax_pay_amounts:r", "financial.tax_pay_amount_changes:r"], ignoreOrder: true);
        afterDown.ShouldBe(0);
    }

    // TEMPORARY: the paid_entry_count columns go when registrations move to the website.
    [Fact(DisplayName = "Up should add nullable Baker count columns and a pay column that defaults to zero")]
    public async Task Up_ShouldAddColumns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();

        // Act
        var columns = await context.Database.SqlQueryRaw<string>(
            """
            SELECT column_name || ':' || is_nullable || ':' || COALESCE(column_default, '') AS "Value"
            FROM information_schema.columns
            WHERE (table_schema = 'app' AND table_name = 'tournaments' AND column_name LIKE 'paid_entry_count%')
               OR (table_schema = 'financial' AND table_name = 'tax_returns' AND column_name = 'pay')
            """).ToListAsync(ct);
        var check = await ReturnAmountsCheckAsync(context, ct);

        // Assert
        columns.ShouldBe(["paid_entry_count:YES:", "paid_entry_count_copied_at_utc:YES:", "pay:NO:0.0"], ignoreOrder: true);
        check.ShouldContain("+ pay");
    }

    [Fact(DisplayName = "Down should restore the return amounts check and drop the new columns")]
    public async Task Down_ShouldRestoreCheckAndDropColumns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();

        // Act
        await migrator.MigrateAsync(PreviousMigration, ct);
        var check = await ReturnAmountsCheckAsync(context, ct);
        var tournaments = await ColumnsAsync(context, "tournaments", ct, "app");
        var returns = await ColumnsAsync(context, "tax_returns", ct);

        // Assert
        check.ShouldNotContain("pay)");
        check.ShouldContain("series_payouts");
        tournaments.ShouldNotContain("paid_entry_count");
        tournaments.ShouldNotContain("paid_entry_count_copied_at_utc");
        returns.ShouldNotContain("pay");
    }

    // Raw SQL, since the aggregate cannot build these states.
    [Theory(DisplayName = "Check constraints should refuse impossible pay rows")]
    [InlineData(2026, 0, 1, "ck_tax_pay_amounts_amount_positive", TestDisplayName = "Zero amount")]
    [InlineData(2026, 10, -1, "ck_tax_pay_amounts_entry_count_when_set_nonnegative", TestDisplayName = "Negative entry count")]
    [InlineData(1, 10, 1, "ck_tax_pay_amounts_tax_year_range", TestDisplayName = "Year 1")]
    public async Task CheckConstraints_ShouldRefuse(int year, int amount, int entryCount, string constraint)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await fixture.ResetAsync();
        await using var context = fixture.CreateDbContext();
        var bowler = BowlerFactory.Create();
        context.Bowlers.Add(bowler);
        await context.SaveChangesAsync(ct);

        // Act
        var exception = await Should.ThrowAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync(
            InsertAmount,
            [Ulid.NewUlid().ToString(), bowler.Id.ToString(), year, (decimal)amount, entryCount], ct));

        // Assert
        exception.ConstraintName.ShouldBe(constraint);
    }

    [Fact(DisplayName = "One bowler should have one pay row a year")]
    public async Task UniqueIndex_ShouldRefuseSecondRowForBowlerAndYear()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await fixture.ResetAsync();
        await using var context = fixture.CreateDbContext();
        var bowler = BowlerFactory.Create();
        context.Bowlers.Add(bowler);
        await context.SaveChangesAsync(ct);
        await context.Database.ExecuteSqlRawAsync(
            InsertAmount, [Ulid.NewUlid().ToString(), bowler.Id.ToString(), 2026, 10m, 1], ct);

        // Act
        var exception = await Should.ThrowAsync<UniqueConstraintException>(() => context.Database.ExecuteSqlRawAsync(
            InsertAmount, [Ulid.NewUlid().ToString(), bowler.Id.ToString(), 2026, 20m, 1], ct));

        // Assert
        exception.InnerException.ShouldBeOfType<PostgresException>().ConstraintName.ShouldBe("ix_tax_pay_amounts_tax_year_bowler_id");
    }

    private static async Task<int> CountTablesAsync(AppDbContext context, CancellationToken ct)
        => await context.Database.SqlQueryRaw<int>(
            """
            SELECT count(*)::int AS "Value" FROM information_schema.tables
            WHERE table_schema = 'financial' AND table_name LIKE 'tax_pay%'
            """).SingleAsync(ct);

    private static async Task<List<string>> ColumnsAsync(
        AppDbContext context, string table, CancellationToken ct, string schema = "financial")
        => await context.Database.SqlQueryRaw<string>(
            """
            SELECT column_name AS "Value" FROM information_schema.columns
            WHERE table_schema = {0} AND table_name = {1} AND column_name <> 'xmin' ORDER BY ordinal_position
            """, schema, table).ToListAsync(ct);

    private static async Task<string> ReturnAmountsCheckAsync(AppDbContext context, CancellationToken ct)
        => await context.Database.SqlQueryRaw<string>(
            """
            SELECT pg_get_constraintdef(oid) AS "Value" FROM pg_constraint WHERE conname = 'ck_tax_returns_amounts'
            """).SingleAsync(ct);
}
