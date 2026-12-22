using Neba.Api.Features.Tournaments.DeleteOilPattern;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.DeleteOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class DeleteOilPatternRequestValidatorTests
{
    private readonly DeleteOilPatternRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed for a 26-character ID")]
    public void Validate_ShouldSucceed_WhenIdIsWellFormed()
    {
        // Arrange
        var request = new DeleteOilPatternRequest { OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E" };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should fail for a missing or wrong-length ID")]
    [InlineData("", "DeleteOilPatternRequest.IdRequired", TestDisplayName = "empty")]
    [InlineData("abc", "DeleteOilPatternRequest.IdInvalidLength", TestDisplayName = "too short")]
    public void Validate_ShouldFail_WhenIdIsBad(string id, string errorCode)
    {
        // Arrange
        var request = new DeleteOilPatternRequest { OilPatternId = id };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(e => e.ErrorCode == errorCode);
    }
}
