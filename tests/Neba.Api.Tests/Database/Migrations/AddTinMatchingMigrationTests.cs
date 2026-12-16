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
public sealed class AddTinMatchingMigrationTests(AppDbContextFixture fixture) : IClassFixture<AppDbContextFixture>
{
    private const string PreviousMigration = "20261210001241_AddTaxReportingEarnings";

    [Fact(DisplayName = "Up should create ordered columns and delete rules, and Down should drop the tables")]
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
        var columns = await context.Database.SqlQueryRaw<string>(
            """
            SELECT column_name AS "Value" FROM information_schema.columns
            WHERE table_schema = 'financial' AND table_name = 'bowler_tax_profiles' ORDER BY ordinal_position
            """).ToListAsync(ct);
        var deleteRules = await context.Database.SqlQueryRaw<string>(
            """
            SELECT conrelid::regclass::text || ':' || confdeltype::text AS "Value" FROM pg_constraint
            WHERE contype = 'f' AND conrelid::regclass::text LIKE 'financial.bowler_tax%'
            """).ToListAsync(ct);
        await migrator.MigrateAsync(PreviousMigration, ct);
        var afterDown = await CountTablesAsync(context, ct);
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        before.ShouldBe(0);
        columns.Where(c => c != "xmin").ShouldBe(
        [
            "id", "bowler_id", "owner", "status", "failed_before_check", "pair_hash", "ssn_hash", "attempts_used", "last_attempt_at_utc", "request_id",
            "submission_id", "record_id", "last_error_code", "verified_at_utc", "verified_by", "verified_by_name",
            "verification_reason",
        ]);
        deleteRules.ShouldBe(["financial.bowler_tax_profiles:r", "financial.bowler_tax_history:r", "financial.bowler_tax_differences:c"], ignoreOrder: true);
        afterDown.ShouldBe(0);
    }

    // Raw SQL, since the aggregate cannot build these states.
    [Theory(DisplayName = "Check constraints should refuse impossible rows")]
    [InlineData(1, 1, 4, "ck_bowler_tax_profiles_attempts_used_range", TestDisplayName = "Four tries")]
    [InlineData(1, 2, 1, "ck_bowler_tax_profiles_pending_request", TestDisplayName = "Pending without a request")]
    [InlineData(1, 3, 1, "ck_bowler_tax_profiles_verified", TestDisplayName = "Verified but Software owned")]
    [InlineData(2, 4, 1, "ck_bowler_tax_profiles_", TestDisplayName = "Manual without verifier or reason")]
    public async Task CheckConstraints_ShouldRefuse(int owner, int status, int attempts, string constraint)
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
            "INSERT INTO financial.bowler_tax_profiles (bowler_id, owner, status, failed_before_check, attempts_used) VALUES ({0}, {1}, {2}, false, {3})",
            [bowler.Id.ToString(), owner, status, attempts], ct));

        // Assert
        exception.ConstraintName.ShouldNotBeNull().ShouldStartWith(constraint);
    }

    [Fact(DisplayName = "A manually verified row without a reason should be refused")]
    public async Task CheckConstraints_ShouldRefuse_WhenManuallyVerifiedWithoutReason()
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
            "INSERT INTO financial.bowler_tax_profiles (bowler_id, owner, status, failed_before_check, attempts_used, verified_at_utc, verified_by) " +
            "VALUES ({0}, 2, 4, false, 1, now(), 'staff-1')",
            [bowler.Id.ToString()], ct));

        // Assert
        exception.ConstraintName.ShouldBe("ck_bowler_tax_profiles_manual_reason");
    }

    private static Task<int> CountTablesAsync(AppDbContext context, CancellationToken ct)
        => context.Database.SqlQueryRaw<int>(
            """
            SELECT count(*)::int AS "Value" FROM information_schema.tables
            WHERE table_schema = 'financial' AND table_name IN ('bowler_tax_profiles', 'bowler_tax_history', 'bowler_tax_differences')
            """).SingleAsync(ct);
}