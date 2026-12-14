using Neba.Api.Contracts.TaxReporting.ChangeLegalName;
using Neba.Api.Features.TaxReporting.ChangeLegalName;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.ChangeLegalName;

[UnitTest]
[Component("TaxReporting")]
public sealed class ChangeLegalNameRequestValidatorTests
{
    private readonly ChangeLegalNameRequestValidator _validator = new();

    private static readonly ChangeLegalNameRequest Good = new()
    {
        BowlerId = "01JSTX1234567890ABCDEFGHJK",
        LegalName = new ChangeLegalNameInput { FirstName = new string('a', 31), MiddleName = new string('a', 31), LastName = new string('a', 63), Suffix = "Jr.", Nickname = new string('a', 31), Reason = "Because", Version = 1 }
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
    [InlineData("id", "ChangeLegalNameRequest.BowlerIdInvalid", TestDisplayName = "Bad id")]
    [InlineData("noReason", "ChangeLegalNameRequest.ReasonRequired", TestDisplayName = "No reason")]
    [InlineData("longReason", "ChangeLegalNameRequest.ReasonTooLong", TestDisplayName = "Reason of 501")]
    [InlineData("noFirst", "ChangeLegalNameRequest.FirstNameRequired", TestDisplayName = "No first name")]
    [InlineData("longFirst", "ChangeLegalNameRequest.FirstNameTooLong", TestDisplayName = "First name of 32")]
    [InlineData("longMiddle", "ChangeLegalNameRequest.MiddleNameTooLong", TestDisplayName = "Middle name of 32")]
    [InlineData("noLast", "ChangeLegalNameRequest.LastNameRequired", TestDisplayName = "No last name")]
    [InlineData("longLast", "ChangeLegalNameRequest.LastNameTooLong", TestDisplayName = "Last name of 64")]
    [InlineData("longNickname", "ChangeLegalNameRequest.NicknameTooLong", TestDisplayName = "Nickname of 32")]
    [InlineData("suffix", "ChangeLegalNameRequest.SuffixInvalid", TestDisplayName = "Unknown suffix")]
    public void Validate_ShouldFail_WhenBad(string field, string code)
    {
        // Arrange
        var request = field switch
        {
            "id" => Good with { BowlerId = "nope" },
            "noReason" => Good with { LegalName = Good.LegalName with { Reason = "" } },
            "longReason" => Good with { LegalName = Good.LegalName with { Reason = new string('a', 501) } },
            "noFirst" => Good with { LegalName = Good.LegalName with { FirstName = "" } },
            "longFirst" => Good with { LegalName = Good.LegalName with { FirstName = new string('a', 32) } },
            "longMiddle" => Good with { LegalName = Good.LegalName with { MiddleName = new string('a', 32) } },
            "noLast" => Good with { LegalName = Good.LegalName with { LastName = "" } },
            "longLast" => Good with { LegalName = Good.LegalName with { LastName = new string('a', 64) } },
            "longNickname" => Good with { LegalName = Good.LegalName with { Nickname = new string('a', 32) } },
            "suffix" => Good with { LegalName = Good.LegalName with { Suffix = "Esq." } },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown case."),
        };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }
}