using System.Data;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

using Neba.Api.Legacy;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyWriteConnectionFactoryTests
{
    private const string ReadConnectionString =
        "data source=tcp:software.test,1433;initial catalog=software;user id=reader;password=read-password;encrypt=true";

    private static LegacySettings Settings(string connectionString = ReadConnectionString, string password = "write-password")
        => new()
        {
            ConnectionString = connectionString,
            WriteUsername = "writer",
            WritePassword = password
        };

    [Fact(DisplayName = "The write connection should use the read server and database with the write login")]
    public void Create_ShouldKeepServerAndDatabase_AndReplaceLogin()
    {
        // Arrange: characters that mean something in a connection string.
        const string password = "p;a'ss=\"word {1}";
        var factory = new LegacyWriteConnectionFactory(Options.Create(Settings(password: password)));

        // Act
        using var connection = factory.Create();

        // Assert
        var built = new SqlConnectionStringBuilder(connection.ConnectionString);
        built.DataSource.ShouldBe("tcp:software.test,1433");
        built.InitialCatalog.ShouldBe("software");
        built.UserID.ShouldBe("writer");
        built.Password.ShouldBe(password);
        built.Encrypt.ShouldBe(SqlConnectionEncryptOption.Mandatory);
        connection.State.ShouldBe(ConnectionState.Closed);
    }

    [Theory(DisplayName = "The write connection should drop any other way of signing in")]
    [InlineData("data source=test;integrated security=true", TestDisplayName = "Integrated security")]
    [InlineData("data source=test;authentication=Active Directory Default", TestDisplayName = "Authentication method")]
    public void BuildConnectionString_ShouldClearOtherSignIn(string connectionString)
    {
        // Arrange
        var settings = Settings(connectionString);

        // Act
        var built = new SqlConnectionStringBuilder(LegacyWriteConnectionFactory.BuildConnectionString(settings));

        // Assert
        built.IntegratedSecurity.ShouldBeFalse();
        built.Authentication.ShouldBe(SqlAuthenticationMethod.NotSpecified);
        built.UserID.ShouldBe("writer");
    }

    [Theory(DisplayName = "The write connection should be refused when any of its settings is missing")]
    [InlineData("", "writer", "write-password", TestDisplayName = "No connection string")]
    [InlineData("data source=test", " ", "write-password", TestDisplayName = "Blank user")]
    [InlineData("data source=test", "writer", "", TestDisplayName = "No password")]
    public void BuildConnectionString_ShouldThrow_WhenNotConfigured(string connectionString, string username, string password)
    {
        // Arrange
        var settings = new LegacySettings
        {
            ConnectionString = connectionString,
            WriteUsername = username,
            WritePassword = password
        };

        // Act
        var exception = Record.Exception(() => LegacyWriteConnectionFactory.BuildConnectionString(settings));

        // Assert
        settings.CanWrite.ShouldBeFalse();
        exception.ShouldBeOfType<InvalidOperationException>();
    }
}
