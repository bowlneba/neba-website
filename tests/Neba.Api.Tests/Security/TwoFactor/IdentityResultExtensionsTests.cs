using Microsoft.AspNetCore.Identity;

using Neba.Api.Security.TwoFactor;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.TwoFactor;

[UnitTest]
[Component("Security")]
public sealed class IdentityResultExtensionsTests
{
    [Fact(DisplayName = "EnsureSucceeded does nothing for a successful result")]
    public void EnsureSucceeded_ShouldNotThrow_WhenSucceeded()
    {
        // Arrange
        var result = IdentityResult.Success;

        // Act
        var exception = Record.Exception(() => result.EnsureSucceeded("save the user"));

        // Assert
        exception.ShouldBeNull();
    }

    [Fact(DisplayName = "EnsureSucceeded throws, naming the action and every error code")]
    public void EnsureSucceeded_ShouldThrow_WhenFailed()
    {
        // Arrange
        var result = IdentityResult.Failed(
            new IdentityError { Code = "ConcurrencyFailure" },
            new IdentityError { Code = "DefaultError" });

        // Act
        var exception = Record.Exception(() => result.EnsureSucceeded("save the user"));

        // Assert
        exception.ShouldBeOfType<InvalidOperationException>()
            .Message.ShouldBe("Could not save the user: ConcurrencyFailure, DefaultError.");
    }
}
