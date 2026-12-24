using Neba.Api.Features.Fines.UpdateFineTemplate;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.UpdateFineTemplate;

[UnitTest]
[Component("Fines")]
public sealed class UpdateFineTemplateRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = UpdateFineTemplateRequestFactory.Create();

        // Act
        var result = new UpdateFineTemplateRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse an ID that is not a ULID")]
    public void Validate_ShouldFail_WhenIdIsNotAUlid()
    {
        // Arrange
        var request = UpdateFineTemplateRequestFactory.Create(fineTemplateId: "nope");

        // Act
        var result = new UpdateFineTemplateRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "UpdateFineTemplateRequest.FineTemplateIdInvalidFormat");
    }

    [Fact(DisplayName = "Validate should refuse a request with an invalid fine")]
    public void Validate_ShouldFail_WhenFineIsInvalid()
    {
        // Arrange
        var request = UpdateFineTemplateRequestFactory.Create(fineTemplate: FineTemplateInputFactory.Create(description: ""));

        // Act
        var result = new UpdateFineTemplateRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "FineTemplateInput.DescriptionRequired");
    }
}
