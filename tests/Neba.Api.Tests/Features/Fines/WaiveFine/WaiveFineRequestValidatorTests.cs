using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Fines.WaiveFine;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.WaiveFine;

[UnitTest]
[Component("Fines")]
public sealed class WaiveFineRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = WaiveFineRequestFactory.Create();

        // Act
        var result = new WaiveFineRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad fine ID")]
    public void Validate_ShouldFail_WhenFineIdIsInvalid()
    {
        // Arrange
        var request = WaiveFineRequestFactory.Create(fineId: "abc");

        // Act
        var result = new WaiveFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "WaiveFineRequest.FineIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a missing reason")]
    public void Validate_ShouldFail_WhenReasonIsMissing()
    {
        // Arrange
        var request = WaiveFineRequestFactory.Create(reason: "");

        // Act
        var result = new WaiveFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "WaiveFineRequest.ReasonRequired");
    }

    [Fact(DisplayName = "Validate should refuse a reason that is too long")]
    public void Validate_ShouldFail_WhenReasonIsTooLong()
    {
        // Arrange
        var request = WaiveFineRequestFactory.Create(reason: new string('a', FineLimits.MaxNoteLength + 1));

        // Act
        var result = new WaiveFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "WaiveFineRequest.ReasonTooLong");
    }
}
