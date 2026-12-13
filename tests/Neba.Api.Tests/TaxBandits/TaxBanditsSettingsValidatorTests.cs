using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxBandits;

namespace Neba.Api.Tests.TaxBandits;

[UnitTest]
[Component("TaxBandits")]
public sealed class TaxBanditsSettingsValidatorTests
{
    private static ValidateOptionsResult Validate(TaxBanditsSettings settings, string environment = "Production")
    {
        var host = new Mock<IHostEnvironment>(MockBehavior.Strict);
        host.SetupGet(h => h.EnvironmentName).Returns(environment);

        return new TaxBanditsSettingsValidator(host.Object).Validate(null, settings);
    }

    [Fact(DisplayName = "Settings with all five values should pass")]
    public void Validate_ShouldSucceed_WhenSettingsAreComplete()
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create();

        // Act
        var result = Validate(settings);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Theory(DisplayName = "A blank key should fail and be named")]
    [InlineData("", "secret", "token", "reference", "ClientId", TestDisplayName = "Client id")]
    [InlineData("id", "", "token", "reference", "ClientSecret", TestDisplayName = "Client secret")]
    [InlineData("id", "secret", "", "reference", "UserToken", TestDisplayName = "User token")]
    [InlineData("id", "secret", "token", "", "ReferenceId", TestDisplayName = "Reference id")]
    public void Validate_ShouldFail_WhenAKeyIsBlank(
        string clientId, string clientSecret, string userToken, string referenceId, string expected)
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(clientId, clientSecret, userToken, referenceId);

        // Act
        var result = Validate(settings);

        // Assert
        result.Failures.ShouldNotBeNull()
            .ShouldHaveSingleItem()
            .ShouldBe($"TaxBandits:{expected} is required and holds no spaces.");
    }

    [Fact(DisplayName = "A key with a space should fail without the value in the message")]
    public void Validate_ShouldFailWithoutTheValue_WhenAKeyHoldsASpace()
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(clientSecret: "half other-half");

        // Act
        var result = Validate(settings);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldNotBeNull().ShouldContain("TaxBandits:ClientSecret");
        result.FailureMessage.ShouldNotContain("other-half");
    }

    [Theory(DisplayName = "The environment should be Sandbox or Live in any case")]
    [InlineData("Sandbox", TestDisplayName = "Sandbox")]
    [InlineData("sandbox", TestDisplayName = "Lower sandbox")]
    [InlineData("Live", TestDisplayName = "Live")]
    [InlineData("LIVE", TestDisplayName = "Upper live")]
    public void Validate_ShouldSucceed_WhenEnvironmentIsKnown(string taxBanditsEnvironment)
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(environment: taxBanditsEnvironment);

        // Act
        var result = Validate(settings);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Theory(DisplayName = "Any other environment should fail")]
    [InlineData("", TestDisplayName = "Blank")]
    [InlineData("Production", TestDisplayName = "Production")]
    public void Validate_ShouldFail_WhenEnvironmentIsUnknown(string taxBanditsEnvironment)
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(environment: taxBanditsEnvironment);

        // Act
        var result = Validate(settings);

        // Assert
        result.Failures.ShouldNotBeNull()
            .ShouldHaveSingleItem()
            .ShouldBe("TaxBandits:Environment must be Sandbox or Live.");
    }

    [Fact(DisplayName = "Live should fail in Development")]
    public void Validate_ShouldFail_WhenLiveInDevelopment()
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(environment: "Live");

        // Act
        var result = Validate(settings, "Development");

        // Assert
        result.Failures.ShouldNotBeNull()
            .ShouldHaveSingleItem()
            .ShouldBe("TaxBandits Live is not allowed in Development.");
    }
}
