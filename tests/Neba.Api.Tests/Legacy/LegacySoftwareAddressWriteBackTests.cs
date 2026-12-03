using Microsoft.Extensions.Options;

using Neba.Api.Legacy;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy;

[UnitTest]
[Component("Legacy")]
public sealed class LegacySoftwareAddressWriteBackTests
{
    [Theory(DisplayName = "Write-back should be on only with a connection string, a user and a password")]
    [InlineData("data source=test", "writer", "write-password", true, TestDisplayName = "All three")]
    [InlineData("", "writer", "write-password", false, TestDisplayName = "No connection string")]
    [InlineData("data source=test", " ", "write-password", false, TestDisplayName = "Blank user")]
    [InlineData("data source=test", "writer", "", false, TestDisplayName = "No password")]
    public void IsEnabled_ShouldNeedAllThreeSettings(string connectionString, string username, string password, bool enabled)
    {
        // Arrange
        var sut = new LegacySoftwareAddressWriteBack(Options.Create(new LegacySettings
        {
            ConnectionString = connectionString,
            WriteUsername = username,
            WritePassword = password
        }));

        // Act
        var result = sut.IsEnabled;

        // Assert
        result.ShouldBe(enabled);
    }
}
