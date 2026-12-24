using Neba.Api.Features.Fines.UndoFinePayment;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.UndoFinePayment;

[UnitTest]
[Component("Fines")]
public sealed class UndoFinePaymentRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = UndoFinePaymentRequestFactory.Create();

        // Act
        var result = new UndoFinePaymentRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad fine ID")]
    public void Validate_ShouldFail_WhenFineIdIsInvalid()
    {
        // Arrange
        var request = UndoFinePaymentRequestFactory.Create(fineId: "abc");

        // Act
        var result = new UndoFinePaymentRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "UndoFinePaymentRequest.FineIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a missing version")]
    public void Validate_ShouldFail_WhenVersionIsMissing()
    {
        // Arrange
        var request = UndoFinePaymentRequestFactory.Create();
        request.Version = null;

        // Act
        var result = new UndoFinePaymentRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "UndoFinePaymentRequest.VersionRequired");
    }
}
