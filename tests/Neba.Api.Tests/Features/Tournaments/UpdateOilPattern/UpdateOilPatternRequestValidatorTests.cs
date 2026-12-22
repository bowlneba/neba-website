using Neba.Api.Features.Tournaments.UpdateOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;

namespace Neba.Api.Tests.Features.Tournaments.UpdateOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class UpdateOilPatternRequestValidatorTests
{
    private readonly UpdateOilPatternRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed when the request is valid")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange

        // Act
        var result = _validator.Validate(UpdateOilPatternRequestFactory.Create());

        // Assert
        result.Errors.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Validate should fail for a missing or wrong-length ID")]
    [InlineData("", "UpdateOilPatternRequest.IdRequired", TestDisplayName = "empty")]
    [InlineData("abc", "UpdateOilPatternRequest.IdInvalidLength", TestDisplayName = "too short")]
    public void Validate_ShouldFail_WhenIdIsBad(string id, string errorCode)
    {
        // Arrange

        // Act
        var result = _validator.Validate(UpdateOilPatternRequestFactory.Create(oilPatternId: id));

        // Assert
        result.Errors.ShouldContain(e => e.ErrorCode == errorCode);
    }

    [Fact(DisplayName = "Validate should apply the oil pattern rules")]
    public void Validate_ShouldFail_WhenOilPatternIsOutsideLimits()
    {
        // Arrange
        var request = UpdateOilPatternRequestFactory.Create(oilPattern: OilPatternInputFactory.Create(length: 61));

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("OilPatternInput.LengthTooLong");
    }
}
