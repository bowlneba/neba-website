using System.Globalization;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class DeliveryMethodTests
{
    [Theory(DisplayName = "Delivery should follow email and the date")]
    [InlineData(true, "2027-01-25T04:59:00Z", "onlineAccess", TestDisplayName = "Email, the 24th in Eastern time")]
    [InlineData(true, "2027-01-25T05:00:00Z", "postalAndOnline", TestDisplayName = "Email, the 25th")]
    [InlineData(false, "2027-01-10T12:00:00Z", "postalOnly", TestDisplayName = "No email, early")]
    [InlineData(false, "2027-02-01T12:00:00Z", "postalOnly", TestDisplayName = "No email, late")]
    public void For_ShouldChooseDelivery(bool hasEmail, string now, string expected)
    {
        // Arrange
        var instant = DateTimeOffset.Parse(now, CultureInfo.InvariantCulture);

        // Act
        var delivery = DeliveryMethod.For(hasEmail, 2026, instant);

        // Assert
        delivery.Name.ShouldBe(expected);
    }

    [Theory(DisplayName = "Each delivery should say whether it uses mail and email")]
    [InlineData("onlineAccess", false, true, TestDisplayName = "Email")]
    [InlineData("postalAndOnline", true, true, TestDisplayName = "Both")]
    [InlineData("postalOnly", true, false, TestDisplayName = "Mail")]
    public void Delivery_ShouldSayWhatItIncludes(string name, bool mail, bool email)
    {
        // Arrange
        var delivery = DeliveryMethod.FromName(name);

        // Act
        var includes = (delivery.IncludesMail, delivery.IncludesEmail);

        // Assert
        includes.ShouldBe((mail, email));
    }
}
