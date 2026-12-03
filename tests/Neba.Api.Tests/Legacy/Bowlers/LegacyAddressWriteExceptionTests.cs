using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyAddressWriteExceptionTests
{
    [Fact(DisplayName = "Sanitize should keep only the type name of a failure that is not from SQL Server")]
    public void Sanitize_ShouldKeepTypeNameOnly_WhenNotSqlException()
    {
        // Arrange
        var original = new InvalidOperationException("123 Secret Lane", new FormatException("Hiddenville"));

        // Act
        var sanitized = LegacyAddressWriteException.Sanitize(original);

        // Assert
        sanitized.Message.ShouldBe("Writing an address to the Software failed (InvalidOperationException).");
        sanitized.InnerException.ShouldBeNull();
        sanitized.ErrorNumber.ShouldBeNull();
    }
}
