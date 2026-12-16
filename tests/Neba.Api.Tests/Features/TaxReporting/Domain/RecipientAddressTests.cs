using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class RecipientAddressTests
{
    [Theory(DisplayName = "Street and unit hold 46 characters")]
    [InlineData(46, 1, true, TestDisplayName = "Street of 46")]
    [InlineData(47, 1, false, TestDisplayName = "Street of 47")]
    [InlineData(1, 46, true, TestDisplayName = "Unit of 46")]
    [InlineData(1, 47, false, TestDisplayName = "Unit of 47")]
    public void Create_ShouldHonorAddressLimits(int streetLength, int unitLength, bool fits)
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(
            street: new string('a', streetLength), unit: new string('b', unitLength));

        // Act
        var result = RecipientAddress.Create(address);

        // Assert
        result.IsError.ShouldBe(!fits);

        if (!fits)
        {
            result.FirstError.ShouldBe(TaxReturnErrors.AddressTooLong);
        }
    }

    [Theory(DisplayName = "A city holds 50 characters")]
    [InlineData(50, true, TestDisplayName = "City of 50")]
    [InlineData(51, false, TestDisplayName = "City of 51")]
    public void Create_ShouldHonorTheCityLimit(int length, bool fits)
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(city: new string('c', length));

        // Act
        var result = RecipientAddress.Create(address);

        // Assert
        result.IsError.ShouldBe(!fits);
    }

    [Fact(DisplayName = "No address should be refused")]
    public void Create_ShouldRefuseNoAddress()
    {
        // Arrange

        // Act
        var result = RecipientAddress.Create(null);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.AddressRequired);
    }

    [Fact(DisplayName = "An address outside the United States should be refused")]
    public void Create_ShouldRefuseACanadianAddress()
    {
        // Arrange
        var address = AddressFactory.CreateCanadianAddress();

        // Act
        var result = RecipientAddress.Create(address);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.AddressRequired);
    }

    [Fact(DisplayName = "A nine-digit ZIP and a blank unit should be kept as sent")]
    public void Create_ShouldKeepAZipPlusFourAndDropABlankUnit()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(unit: " ", postalCode: "06103-1234");

        // Act
        var result = RecipientAddressFactory.Create(address);

        // Assert
        result.PostalCode.ShouldBe(address.PostalCode);
        result.Unit.ShouldBeNull();
        result.Region.ShouldBe(address.Region);
        result.ToString().ShouldBe("[REDACTED]");
    }
}
