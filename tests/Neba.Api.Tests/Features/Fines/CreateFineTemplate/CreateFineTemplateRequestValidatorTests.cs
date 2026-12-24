using Neba.Api.Features.Fines.CreateFineTemplate;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.CreateFineTemplate;

[UnitTest]
[Component("Fines")]
public sealed class CreateFineTemplateRequestValidatorTests
{
    [Fact(DisplayName = "Validate should accept a complete request")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange
        var request = CreateFineTemplateRequestFactory.Create();

        // Act
        var result = new CreateFineTemplateRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse a request with an invalid fine")]
    public void Validate_ShouldFail_WhenFineIsInvalid()
    {
        // Arrange
        var request = CreateFineTemplateRequestFactory.Create(FineTemplateInputFactory.Create(name: ""));

        // Act
        var result = new CreateFineTemplateRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == "FineTemplateInput.NameRequired");
    }
}
