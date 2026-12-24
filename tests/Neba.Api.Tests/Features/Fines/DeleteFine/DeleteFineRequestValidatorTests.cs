using Neba.Api.Features.Fines.DeleteFine;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.DeleteFine;

[UnitTest]
[Component("Fines")]
public sealed class DeleteFineRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = DeleteFineRequestFactory.Create();

        // Act
        var result = new DeleteFineRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a bad fine ID")]
    public void Validate_ShouldFail_WhenFineIdIsInvalid()
    {
        // Arrange
        var request = DeleteFineRequestFactory.Create(fineId: "abc");

        // Act
        var result = new DeleteFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "DeleteFineRequest.FineIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a missing version")]
    public void Validate_ShouldFail_WhenVersionIsMissing()
    {
        // Arrange
        var request = DeleteFineRequestFactory.Create();
        request.Version = null;

        // Act
        var result = new DeleteFineRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "DeleteFineRequest.VersionRequired");
    }
}
