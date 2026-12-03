using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contacts.Domain;
using Neba.Api.Geography;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Geography;

[UnitTest]
[Component("Geography")]
public sealed class AddressMatchProtectorTests
{
    private readonly EphemeralDataProtectionProvider _dataProtection = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeLogger<AddressMatchProtector> _logger = new();

    private AddressMatchProtector CreateProtector()
        => new(_dataProtection, _clock, _logger);

    private static Address Match()
        => AddressFactory.CreateUsAddress(unit: AddressFactory.ValidUnit, coordinates: AddressFactory.ValidCoordinates);

    [Fact(DisplayName = "A token should give back the address and coordinates, without the unit")]
    public void Unprotect_ShouldReturnAddressWithoutUnit()
    {
        // Arrange
        var protector = CreateProtector();
        var token = protector.Protect(Match());

        // Act
        var result = protector.Unprotect(token);

        // Assert
        result.Value.ShouldBe(Match() with { Unit = null });
    }

    [Fact(DisplayName = "A token should not show the address as readable text")]
    public void Protect_ShouldNotExposeAddress()
    {
        // Arrange
        var protector = CreateProtector();

        // Act
        var token = protector.Protect(Match());

        // Assert
        token.ShouldNotContain("Hartford");
        token.ShouldNotContain("Main");
    }

    [Fact(DisplayName = "Protect should refuse an address without coordinates")]
    public void Protect_ShouldThrow_WhenNoCoordinates()
    {
        // Arrange
        var protector = CreateProtector();

        // Act
        var act = () => protector.Protect(AddressFactory.CreateUsAddress());

        // Assert
        Should.Throw<ArgumentException>(act);
    }

    [Theory(DisplayName = "A token should work for one hour and no longer")]
    [InlineData(3599, true, TestDisplayName = "Just inside the hour")]
    [InlineData(3600, false, TestDisplayName = "On the hour")]
    [InlineData(3601, false, TestDisplayName = "Past the hour")]
    public void Unprotect_ShouldExpireAfterOneHour(int secondsLater, bool accepted)
    {
        // Arrange
        var protector = CreateProtector();
        var token = protector.Protect(Match());
        _clock.Advance(TimeSpan.FromSeconds(secondsLater));

        // Act
        var result = protector.Unprotect(token);

        // Assert
        result.IsError.ShouldBe(!accepted);
    }

    [Theory(DisplayName = "An empty or made-up token should be refused")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Whitespace")]
    [InlineData("not-a-token", TestDisplayName = "Made up")]
    public void Unprotect_ShouldRefuseBadToken(string token)
    {
        // Arrange
        var protector = CreateProtector();

        // Act
        var result = protector.Unprotect(token);

        // Assert
        result.FirstError.ShouldBe(AddressErrors.MatchNotValid);
    }

    [Fact(DisplayName = "A changed token should be refused, logging only the failure type")]
    public void Unprotect_ShouldRefuseTamperedToken()
    {
        // Arrange
        var protector = CreateProtector();
        var token = protector.Protect(Match());
        var middle = token.Length / 2;
        var tampered = string.Concat(token.AsSpan(0, middle), token[middle] == 'A' ? "B" : "A", token.AsSpan(middle + 1));

        // Act
        var result = protector.Unprotect(tampered);

        // Assert
        result.FirstError.ShouldBe(AddressErrors.MatchNotValid);
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldStartWith("An address match token was rejected (");
        record.Exception.ShouldBeNull();
    }

    [Fact(DisplayName = "A token protected for another purpose should be refused")]
    public void Unprotect_ShouldRefuseForeignPurpose()
    {
        // Arrange
        var foreign = _dataProtection.CreateProtector("another-purpose").Protect("{}");

        // Act
        var result = CreateProtector().Unprotect(foreign);

        // Assert
        result.FirstError.ShouldBe(AddressErrors.MatchNotValid);
    }

    [Theory(DisplayName = "A readable token that does not hold a usable address should be refused")]
    [InlineData("null", TestDisplayName = "Null payload")]
    [InlineData("""{"Street":"123 Main St","City":"Hartford","Region":"CT","Country":"MX","PostalCode":"06103","Latitude":41.7,"Longitude":-72.6,"ExpiresAt":"2099-01-01T00:00:00Z"}""", TestDisplayName = "Unknown country")]
    [InlineData("""{"Street":"123 Main St","City":"Hartford","Region":"CT","Country":"US","PostalCode":"06103","Latitude":141.7,"Longitude":-72.6,"ExpiresAt":"2099-01-01T00:00:00Z"}""", TestDisplayName = "Bad coordinates")]
    [InlineData("""{"Street":"","City":"Hartford","Region":"CT","Country":"US","PostalCode":"06103","Latitude":41.7,"Longitude":-72.6,"ExpiresAt":"2099-01-01T00:00:00Z"}""", TestDisplayName = "Invalid address")]
    public void Unprotect_ShouldRefuseUnusablePayload(string payload)
    {
        // Arrange
        var token = _dataProtection.CreateProtector(AddressMatchProtector.Purpose).Protect(payload);

        // Act
        var result = CreateProtector().Unprotect(token);

        // Assert
        result.FirstError.ShouldBe(AddressErrors.MatchNotValid);
    }
}
