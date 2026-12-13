using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Bowlers")]
public sealed class AddBowlerSsnsMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261203131747_AddAddressVerification";

    private const string TableExistsSql =
        "SELECT count(*)::int AS \"Value\" FROM information_schema.tables WHERE table_schema = 'financial' AND table_name = 'bowler_ssns'";

    // The tests migrate down, so bring the schema back to the latest migration before each one.
    public async ValueTask InitializeAsync()
    {
        await using var context = fixture.CreateDbContext();
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "Up should create bowler_ssns with its columns, unique hash index, cascading bowler key and check constraint")]
    public async Task Up_ShouldCreateTableWithItsConstraints()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var columns = await context.Database
            .SqlQueryRaw<string>(
                "SELECT column_name AS \"Value\" FROM information_schema.columns WHERE table_schema = 'financial' AND table_name = 'bowler_ssns' ORDER BY column_name")
            .ToListAsync(ct);
        columns.ShouldBe(["bowler_id", "ssn_encrypted", "ssn_hash"]);

        var hashIndex = await context.Database
            .SqlQueryRaw<string>(
                "SELECT indexdef AS \"Value\" FROM pg_indexes WHERE schemaname = 'financial' AND indexname = 'ix_bowler_ssns_ssn_hash'")
            .SingleAsync(ct);
        hashIndex.ShouldContain("UNIQUE");
        hashIndex.ShouldContain("(ssn_hash)");

        var deleteAction = await context.Database
            .SqlQueryRaw<string>(
                "SELECT confdeltype::text AS \"Value\" FROM pg_constraint WHERE conname = 'fk_bowler_ssns_bowlers_bowler_id'")
            .SingleAsync(ct);
        deleteAction.ShouldBe("c");

        var checkConstraints = await context.Database
            .SqlQueryRaw<string>(
                "SELECT conname AS \"Value\" FROM pg_constraint WHERE conname = 'ck_bowler_ssns_ssn_present'")
            .ToListAsync(ct);
        checkConstraints.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "Down should drop bowler_ssns")]
    public async Task Down_ShouldDropTable()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();

        // Act
        await migrator.MigrateAsync(PreviousMigration, ct);

        // Assert
        var tableCount = await context.Database.SqlQueryRaw<int>(TableExistsSql).SingleAsync(ct);
        tableCount.ShouldBe(0);
    }
}