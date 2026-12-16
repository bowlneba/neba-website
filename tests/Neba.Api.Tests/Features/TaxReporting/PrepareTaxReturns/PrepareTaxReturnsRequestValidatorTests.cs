using System.Text.Json;

using FluentValidation.TestHelper;

using Neba.Api.Compliance;
using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.PrepareTaxReturns;

[UnitTest]
[Component("TaxReporting")]
public sealed class PrepareTaxReturnsRequestValidatorTests
{
    private const string Id = "01000000000000000000000001";

    private static PrepareTaxReturnsRequest Request(params OverrideReasonInput[] reasons)
        => new() { Year = 2026, Form = "1099-misc", Preparation = new() { OverrideReasons = reasons } };

    private static OverrideReasonInput Reason(string bowlerId = Id, string reason = "By phone.")
        => new() { BowlerId = bowlerId, Reason = reason };

    [Fact(DisplayName = "A 500 character reason should pass")]
    public void Validate_ShouldPass()
    {
        // Arrange
        var request = Request(Reason(reason: new string('a', 500)));

        // Act
        var result = new PrepareTaxReturnsRequestValidator().TestValidate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "A bad reason should be refused with its code")]
    [InlineData("01000000000000000000000001", "", "PrepareTaxReturnsRequest.ReasonRequired", TestDisplayName = "Blank")]
    [InlineData("nope", "By phone.", "PrepareTaxReturnsRequest.IdInvalid", TestDisplayName = "Bad id")]
    public void Validate_ShouldRefuseReason(string bowlerId, string reason, string code)
    {
        // Arrange
        var request = Request(Reason(bowlerId, reason));

        // Act
        var result = new PrepareTaxReturnsRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }

    [Fact(DisplayName = "A 501 character reason should be refused")]
    public void Validate_ShouldRefuseLongReason()
    {
        // Arrange
        var request = Request(Reason(reason: new string('a', 501)));

        // Act
        var result = new PrepareTaxReturnsRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("PrepareTaxReturnsRequest.ReasonTooLong");
    }

    [Fact(DisplayName = "A bowler named twice, in any case, should be refused")]
    public void Validate_ShouldRefuseRepeats()
    {
        // Arrange
        var request = Request(Reason("01HZZZZZZZZZZZZZZZZZZZZZZZ"), Reason("01hzzzzzzzzzzzzzzzzzzzzzzz"));

        // Act
        var result = new PrepareTaxReturnsRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "PrepareTaxReturnsRequest.ReasonsRepeated");
    }

    [Fact(DisplayName = "A Prepare request's reason should not reach the API audit")]
    public void Scrub_ShouldDropReason()
    {
        // Arrange
        var request = Request(Reason(reason: "Spoke with Zebulon Quillfeather"));

        // Act
        var scrubbed = AuditPayloadScrubber.Scrub(request);

        // Assert
        JsonSerializer.Serialize(scrubbed).ShouldNotContain("Quillfeather");
    }
}
