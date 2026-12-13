using Neba.Api.Contracts.TaxReporting.ReturnToSoftware;
using Neba.Api.Features.TaxReporting.ReturnToSoftware;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.ReturnToSoftware;

[UnitTest]
[Component("TaxReporting")]
public sealed class ReturnToSoftwareRequestValidatorTests
{
    private readonly ReturnToSoftwareRequestValidator _validator = new();

    private static readonly ReturnToSoftwareRequest Good = new()
    {
        BowlerId = "01JSTX1234567890ABCDEFGHJK",
        NameOwner = new ReturnToSoftwareInput { Owner = "Software", Reason = "Because", Version = 1 }
    };

    [Fact(DisplayName = "A good request should pass")]
    public void Validate_ShouldPass_WhenWellFormed()
    {
        // Arrange

        // Act
        var result = _validator.Validate(Good);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "A bad value should be refused with its code")]
    [InlineData("id", "ReturnToSoftwareRequest.BowlerIdInvalid", TestDisplayName = "Bad id")]
    [InlineData("noReason", "ReturnToSoftwareRequest.ReasonRequired", TestDisplayName = "No reason")]
    [InlineData("longReason", "ReturnToSoftwareRequest.ReasonTooLong", TestDisplayName = "Reason of 501")]
    [InlineData("owner", "ReturnToSoftwareRequest.OwnerInvalid", TestDisplayName = "Another owner")]
    public void Validate_ShouldFail_WhenBad(string field, string code)
    {
        // Arrange
        var request = field switch
        {
            "id" => Good with { BowlerId = "nope" },
            "noReason" => Good with { NameOwner = Good.NameOwner with { Reason = "" } },
            "longReason" => Good with { NameOwner = Good.NameOwner with { Reason = new string('a', 501) } },
            "owner" => Good with { NameOwner = Good.NameOwner with { Owner = "Website" } },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown case."),
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }
}
