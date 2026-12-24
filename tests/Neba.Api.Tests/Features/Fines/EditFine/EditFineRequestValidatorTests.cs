using Neba.Api.Features.Fines.EditFine;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.EditFine;

[UnitTest]
[Component("Fines")]
public sealed class EditFineRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = EditFineRequestFactory.Create();

        // Act
        var result = new EditFineRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad fine ID")]
    public void Validate_ShouldFail_WhenFineIdIsInvalid()
    {
        // Arrange
        var request = EditFineRequestFactory.Create(fineId: "abc");

        // Act
        var result = new EditFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "EditFineRequest.FineIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse an invalid fine")]
    public void Validate_ShouldFail_WhenFineIsInvalid()
    {
        // Arrange
        var request = EditFineRequestFactory.Create(fine: BowlerFineInputFactory.Create(amount: 0));

        // Act
        var result = new EditFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "BowlerFineInput.AmountNotPositive");
    }
}
