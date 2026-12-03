using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.Api.Database;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Bowlers")]
public sealed class AddAddressVerificationMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>
{
    private const string PreviousMigration = "20261202004524_AddBowlerContactAndDeceased";

    [Fact(DisplayName = "Existing bowlers and centers should survive with defaults and a readable version, and Down should drop the columns")]
    public async Task Up_ShouldKeepExistingRows_AndDownShouldDropColumns()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();

        await migrator.MigrateAsync(PreviousMigration, ct);

        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO app.bowlers (domain_id, first_name, last_name) VALUES ('01JBOWLER00000000000000000', 'David', 'Smith')",
            ct);
        // The only change to centers is the xmin mapping, a system column, so the current model can write the old table.
        context.BowlingCenters.Add(BowlingCenterFactory.Create());
        await context.SaveChangesAsync(ct);
        context.ChangeTracker.Clear();

        // Act
        await migrator.MigrateAsync(cancellationToken: ct);

        // Assert
        var bowler = await context.Bowlers.AsNoTracking().SingleAsync(ct);
        bowler.AddressCannotBeVerified.ShouldBeFalse();
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.SoftwareAddressStatusAt.ShouldBeNull();
        bowler.SoftwarePreviousAddressText.ShouldBeNull();
        bowler.Version.ShouldNotBe(0u);
        (await context.BowlingCenters.AsNoTracking().SingleAsync(ct)).Version.ShouldNotBe(0u);

        await migrator.MigrateAsync(PreviousMigration, ct);
        (await CountNewColumnsAsync(context, ct)).ShouldBe(0);
        await migrator.MigrateAsync(cancellationToken: ct);
        (await CountNewColumnsAsync(context, ct)).ShouldBe(4);
    }

    private static Task<int> CountNewColumnsAsync(AppDbContext context, CancellationToken ct)
        => context.Database
            .SqlQueryRaw<int>(
                """
                SELECT count(*)::int AS "Value" FROM information_schema.columns
                WHERE table_schema = 'app' AND table_name = 'bowlers'
                  AND column_name IN ('address_cannot_be_verified', 'software_address_status',
                      'software_address_status_at_utc', 'software_previous_address_text')
                """)
            .SingleAsync(ct);
}
