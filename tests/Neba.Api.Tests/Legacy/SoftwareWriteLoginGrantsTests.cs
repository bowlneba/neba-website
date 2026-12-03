using System.Diagnostics.CodeAnalysis;

using Microsoft.Data.SqlClient;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy;

// What the grant script leaves the website's write login unable to do. SendBowlerAddressToSoftwareTests runs the job
// under the same grants.
[IntegrationTest]
[Component("Legacy")]
[Collection(nameof(LegacyDatabasesTestScope))]
public sealed class SoftwareWriteLoginGrantsTests(LegacySqlServerFixture legacyFixture)
    : IClassFixture<LegacySqlServerFixture>, IAsyncLifetime
{
    // Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Ownership stays with LegacySqlServerFixture, which disposes it once for the whole run.")]
    private LegacySqlServerDatabase _database = null!;
    private LegacyRestrictedLogin _login = null!;

    public async ValueTask InitializeAsync()
    {
        _database = await legacyFixture.GetOrCreateDatabaseAsync(nameof(SoftwareWriteLoginGrantsTests), async connection =>
        {
            await LegacySoftwareBowlersTable.CreateAsync(connection);
            await using var other = connection.CreateCommand();
            other.CommandText = "CREATE TABLE Tournaments (Id int PRIMARY KEY)";
            await other.ExecuteNonQueryAsync();
        });
        await _database.ResetAsync();
        await LegacySoftwareBowlersTable.InsertAsync(_database.Connection);
        _login = await LegacyRestrictedLogin.CreateAsync(_database, TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync() => await _login.DisposeAsync();

    [Theory(DisplayName = "The write login should be refused everything beyond the address columns")]
    [InlineData("SELECT SSN FROM Bowlers", TestDisplayName = "Read the SSN")]
    [InlineData("SELECT * FROM Bowlers", TestDisplayName = "Read every column")]
    [InlineData("SELECT LastName FROM Bowlers", TestDisplayName = "Read a name")]
    [InlineData("UPDATE Bowlers SET LastName = N'x' WHERE Id = 100001", TestDisplayName = "Update a name")]
    [InlineData("UPDATE Bowlers SET Deceased = 1 WHERE Id = 100001", TestDisplayName = "Update the deceased mark")]
    [InlineData("UPDATE Bowlers SET Id = 2 WHERE Id = 100001", TestDisplayName = "Update the ID")]
    [InlineData("INSERT INTO Bowlers (Id) VALUES (2)", TestDisplayName = "Insert")]
    [InlineData("DELETE FROM Bowlers WHERE Id = 100001", TestDisplayName = "Delete")]
    [InlineData("SELECT Id FROM Tournaments", TestDisplayName = "Read another table")]
    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Constant test statements.")]
    public async Task WriteLogin_ShouldBeRefused(string sql)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var connection = await _login.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;

        // Act
        var exception = await Record.ExceptionAsync(() => command.ExecuteNonQueryAsync(ct));

        // Assert: 229 refuses a statement on the object, 230 on a column.
        exception.ShouldBeOfType<SqlException>().Number.ShouldBeOneOf(229, 230);
    }
}
