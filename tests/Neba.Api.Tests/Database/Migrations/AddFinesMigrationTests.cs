using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Database.Migrations;

[IntegrationTest]
[Component("Fines")]
public sealed class AddFinesMigrationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string PreviousMigration = "20261223191120_DropTournamentPaidEntryCount";

    // The reset between tests empties fine_templates, so migrate down and up to get the starting rows back.
    public async ValueTask InitializeAsync()
    {
        await using var context = fixture.CreateDbContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration);
        await migrator.MigrateAsync();
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Theory(DisplayName = "Up should create each table's columns in reading order")]
    [InlineData("fine_templates", "id,domain_id,name,description,default_amount,is_retired", TestDisplayName = "Templates")]
    [InlineData(
        "bowler_fines",
        "id,domain_id,bowler_id,fine_template_id,name,amount,note,given_tournament_id,given_squad_id,status,paid_on,paid_tournament_id,paid_squad_id,waive_reason",
        TestDisplayName = "Bowler fines")]
    public async Task Up_ShouldOrderColumns(string table, string expected)
    {
        // Arrange
        await using var context = fixture.CreateDbContext();

        // Act
        var columns = await context.Database
            .SqlQuery<string>($"SELECT column_name AS \"Value\" FROM information_schema.columns WHERE table_schema = 'app' AND table_name = {table} ORDER BY ordinal_position")
            .ToListAsync(TestContext.Current.CancellationToken);

        // Assert
        string.Join(',', columns).ShouldBe(expected);
    }

    [Fact(DisplayName = "Up should add the four starting fines with their IDs and amounts")]
    public async Task Up_ShouldAddStartingFines()
    {
        // Arrange
        await using var context = fixture.CreateDbContext();

        // Act
        var templates = await context.FineTemplates.AsNoTracking()
            .ToListAsync(TestContext.Current.CancellationToken);

        // Assert
        templates.Select(template => (template.Id.ToString(), template.Name, template.DefaultAmount, template.IsRetired))
            .ShouldBe(
                [
                    ("01MAJNHX00DQ5AA2RZK9Q060ST", "Incomplete scoresheet", 10m, false),
                    ("01MAJNHX00GSTKNDXGQV1KTCZM", "Improper shirt", 10m, false),
                    ("01MAJNHX00W0VTHPN883T4CDJJ", "No-call no-show", 10m, false),
                    ("01MAJNHX00V6JYXZ1TFTA83HZD", "Conduct", 25m, false)
                ],
                ignoreOrder: true);
    }

    [Fact(DisplayName = "Two fines should not share a name, ignoring case")]
    public async Task Up_ShouldRefuseSameNameInAnotherCase()
    {
        // Arrange
        await using var context = fixture.CreateDbContext();

        // Act
        Task act() => context.Database.ExecuteSqlRawAsync(
            "INSERT INTO app.fine_templates (domain_id, name, description, default_amount, is_retired) "
            + "VALUES ('01MAJNHX00000000000000000A', 'CONDUCT', 'x', 1, false)",
            TestContext.Current.CancellationToken);

        // Assert
        var exception = await Should.ThrowAsync<UniqueConstraintException>(act);
        exception.InnerException.ShouldBeOfType<PostgresException>().ConstraintName.ShouldBe("ix_fine_templates_name_lower");
    }

    [Fact(DisplayName = "Down should drop both tables")]
    public async Task Down_ShouldDropTables()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();

        // Act
        await context.GetService<IMigrator>().MigrateAsync(PreviousMigration, ct);

        // Assert
        var tables = await context.Database
            .SqlQueryRaw<string>("SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'app' AND table_name IN ('fine_templates', 'bowler_fines')")
            .ToListAsync(ct);
        tables.ShouldBeEmpty();
    }
}
