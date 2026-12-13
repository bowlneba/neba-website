using Neba.Api.Contracts.TaxReporting.VerifyTinManually;
using Neba.Api.Features.TaxReporting.VerifyTinManually;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.VerifyTinManually;

[UnitTest]
[Component("TaxReporting")]
public sealed class VerifyTinManuallyRequestValidatorTests
{
    private readonly VerifyTinManuallyRequestValidator _validator = new();

    private static readonly VerifyTinManuallyRequest Good = new()
    {
        BowlerId = "01JSTX1234567890ABCDEFGHJK",
        Verification = new VerifyTinManuallyInput { Reason = new string('a', 500), Version = 1 }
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
    [InlineData("id", "VerifyTinManuallyRequest.BowlerIdInvalid", TestDisplayName = "Bad id")]
    [InlineData("noReason", "VerifyTinManuallyRequest.ReasonRequired", TestDisplayName = "No reason")]
    [InlineData("longReason", "VerifyTinManuallyRequest.ReasonTooLong", TestDisplayName = "Reason of 501")]
    public void Validate_ShouldFail_WhenBad(string field, string code)
    {
        // Arrange
        var request = field switch
        {
            "id" => Good with { BowlerId = "nope" },
            "noReason" => Good with { Verification = Good.Verification with { Reason = "" } },
            "longReason" => Good with { Verification = Good.Verification with { Reason = new string('a', 501) } },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown case."),
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }
}
