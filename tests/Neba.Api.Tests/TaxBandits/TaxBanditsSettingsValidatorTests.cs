using System.Security.Cryptography;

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

    [Theory(DisplayName = "Each unspaced payer value and the public key should refuse a space")]
    [InlineData("PayerBusinessId", TestDisplayName = "Business id")]
    [InlineData("PayerContactPhone", TestDisplayName = "Phone")]
    [InlineData("PayerContactEmail", TestDisplayName = "Email")]
    [InlineData("TinPublicKey", TestDisplayName = "Public key")]
    public void Validate_ShouldFail_WhenAnUnspacedValueHoldsASpace(string key)
    {
        // Arrange
        const string value = "half other-half";
        var settings = TaxBanditsSettingsFactory.Create(
            payerBusinessId: key == "PayerBusinessId" ? value : null,
            payerContactPhone: key == "PayerContactPhone" ? value : null,
            payerContactEmail: key == "PayerContactEmail" ? value : null,
            tinPublicKey: key == "TinPublicKey" ? value : null);

        // Act
        var result = Validate(settings);

        // Assert
        result.Failures.ShouldNotBeNull()
            .ShouldContain($"TaxBandits:{key} holds no spaces.");
    }

    [Theory(DisplayName = "A payer contact name should refuse line breaks and outer spaces")]
    [InlineData("PayerContactFirstName", " Pat", TestDisplayName = "Leading space")]
    [InlineData("PayerContactFirstName", "Pat\n", TestDisplayName = "Line break at the end")]
    [InlineData("PayerContactLastName", "Van\nDyke", TestDisplayName = "Line break inside")]
    [InlineData("PayerContactLastName", "Payer ", TestDisplayName = "Trailing space")]
    public void Validate_ShouldFail_WhenAPayerNameIsUntidy(string key, string value)
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(
            payerContactFirstName: key == "PayerContactFirstName" ? value : null,
            payerContactLastName: key == "PayerContactLastName" ? value : null);

        // Act
        var result = Validate(settings);

        // Assert
        result.Failures.ShouldNotBeNull()
            .ShouldHaveSingleItem()
            .ShouldBe($"TaxBandits:{key} holds no line breaks or outer spaces.");
    }

    [Fact(DisplayName = "A payer contact name with a space inside should pass")]
    public void Validate_ShouldSucceed_WhenAPayerNameHoldsAnInnerSpace()
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(payerContactLastName: "Van Dyke");

        // Act
        var result = Validate(settings);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "A blank payer should not stop startup, and should be reported as missing")]
    public void Validate_ShouldSucceed_WhenThePayerIsBlank()
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(
            payerBusinessId: "",
            payerContactFirstName: "",
            payerContactLastName: "",
            payerContactPhone: "",
            payerContactEmail: "");

        // Act
        var result = Validate(settings);

        // Assert
        result.Succeeded.ShouldBeTrue();
        settings.HasPayer.ShouldBeFalse();
    }

    [Theory(DisplayName = "The payer should be complete only with all five values")]
    [InlineData(null, true, TestDisplayName = "All five")]
    [InlineData("PayerBusinessId", false, TestDisplayName = "No business id")]
    [InlineData("PayerContactFirstName", false, TestDisplayName = "No first name")]
    [InlineData("PayerContactLastName", false, TestDisplayName = "No last name")]
    [InlineData("PayerContactPhone", false, TestDisplayName = "No phone")]
    [InlineData("PayerContactEmail", false, TestDisplayName = "No email")]
    public void HasPayer_ShouldNeedEveryValue(string? blank, bool expected)
    {
        // Arrange
        var settings = TaxBanditsSettingsFactory.Create(
            payerBusinessId: blank == "PayerBusinessId" ? "" : null,
            payerContactFirstName: blank == "PayerContactFirstName" ? "" : null,
            payerContactLastName: blank == "PayerContactLastName" ? "" : null,
            payerContactPhone: blank == "PayerContactPhone" ? "" : null,
            payerContactEmail: blank == "PayerContactEmail" ? "" : null);

        // Act
        var hasPayer = settings.HasPayer;

        // Assert
        hasPayer.ShouldBe(expected);
    }

    [Theory(DisplayName = "A short or unreadable public key should be refused")]
    [InlineData(1024, TestDisplayName = "Short key")]
    [InlineData(0, TestDisplayName = "Not a key")]
    public void Validate_ShouldRefuseBadKey(int bits)
    {
        // Arrange
        using var rsa = RSA.Create(bits == 0 ? 2048 : bits);
        var key = bits == 0 ? "junk" : Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
        var settings = TaxBanditsSettingsFactory.Create(tinPublicKey: key);

        // Act
        var result = Validate(settings);

        // Assert
        result.Failures.ShouldNotBeNull()
            .ShouldHaveSingleItem()
            .ShouldBe("TaxBandits:TinPublicKey is not an RSA public key of 2048 bits or more.");
    }

    [Fact(DisplayName = "A public key of 2048 bits should pass")]
    public void Validate_ShouldAcceptAGoodKey()
    {
        // Arrange
        using var rsa = RSA.Create(2048);
        var settings = TaxBanditsSettingsFactory.Create(
            tinPublicKey: Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()));

        // Act
        var result = Validate(settings);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }
}