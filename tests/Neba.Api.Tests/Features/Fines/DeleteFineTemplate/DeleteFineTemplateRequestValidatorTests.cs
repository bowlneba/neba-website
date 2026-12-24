using Neba.Api.Features.Fines.DeleteFineTemplate;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Fines.DeleteFineTemplate;

[UnitTest]
[Component("Fines")]
public sealed class DeleteFineTemplateRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = new DeleteFineTemplateRequest { FineTemplateId = "01MAJNHX00GSTKNDXGQV1KTCZM" };

        // Act
        var result = new DeleteFineTemplateRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a missing ID")]
    public void Validate_ShouldFail_WhenIdIsMissing()
    {
        // Arrange
        var request = new DeleteFineTemplateRequest();

        // Act
        var result = new DeleteFineTemplateRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "DeleteFineTemplateRequest.FineTemplateIdRequired");
    }

    [Fact(DisplayName = "Validate should refuse an ID that is not a ULID")]
    public void Validate_ShouldFail_WhenIdIsNotAUlid()
    {
        // Arrange
        var request = new DeleteFineTemplateRequest { FineTemplateId = "!!!!!!!!!!!!!!!!!!!!!!!!!!" };

        // Act
        var result = new DeleteFineTemplateRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "DeleteFineTemplateRequest.FineTemplateIdInvalidFormat");
    }
}
