using Neba.Api.Contracts.OilPatterns.CreateOilPattern;
using Neba.Api.Features.Tournaments.CreateOilPattern;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;

namespace Neba.Api.Tests.Features.Tournaments.CreateOilPattern;

[UnitTest]
[Component("Tournaments")]
public sealed class CreateOilPatternRequestValidatorTests
{
    private readonly CreateOilPatternRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed when the request is valid")]
    public void Validate_ShouldSucceed_WhenRequestIsValid()
    {
        // Arrange

        // Act
        var result = _validator.Validate(CreateOilPatternRequestFactory.Create());

        // Assert
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Validate should fail with NameRequired error when Name is empty")]
    public void Validate_ShouldFail_WhenNameIsEmpty()
    {
        // Arrange

        // Act
        var result = _validator.Validate(CreateOilPatternRequestFactory.Create(name: ""));

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e =>
            e.PropertyName == "OilPattern.Name"
            && e.ErrorCode == "OilPatternInput.NameRequired");
    }

    [Fact(DisplayName = "Validate should fail with NameTooLong error when Name exceeds 63 characters")]
    public void Validate_ShouldFail_WhenNameExceedsMaxLength()
    {
        // Arrange

        // Act
        var result = _validator.Validate(CreateOilPatternRequestFactory.Create(name: new string('a', 64)));

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e =>
            e.PropertyName == "OilPattern.Name"
            && e.ErrorCode == "OilPatternInput.NameTooLong");
    }

    [Fact(DisplayName = "Validate should fail with LengthMustBePositive error when Length is zero")]
    public void Validate_ShouldFail_WhenLengthIsZero()
    {
        // Arrange

        // Act
        var result = _validator.Validate(CreateOilPatternRequestFactory.Create(length: 0));

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e =>
            e.PropertyName == "OilPattern.Length"
            && e.ErrorCode == "OilPatternInput.LengthMustBePositive");
    }

    [Fact(DisplayName = "Validate should fail with VolumeMustBePositive error when Volume is zero")]
    public void Validate_ShouldFail_WhenVolumeIsZero()
    {
        // Arrange

        // Act
        var result = _validator.Validate(CreateOilPatternRequestFactory.Create(volume: 0m));

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e =>
            e.PropertyName == "OilPattern.Volume"
            && e.ErrorCode == "OilPatternInput.VolumeMustBePositive");
    }

    [Fact(DisplayName = "Validate should fail with LeftRatioInvalid error when LeftRatio is negative")]
    public void Validate_ShouldFail_WhenLeftRatioIsNegative()
    {
        // Arrange

        // Act
        var result = _validator.Validate(CreateOilPatternRequestFactory.Create(leftRatio: -1m));

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e =>
            e.PropertyName == "OilPattern.LeftRatio"
            && e.ErrorCode == "OilPatternInput.LeftRatioInvalid");
    }

    [Fact(DisplayName = "Validate should fail with RightRatioInvalid error when RightRatio is negative")]
    public void Validate_ShouldFail_WhenRightRatioIsNegative()
    {
        // Arrange

        // Act
        var result = _validator.Validate(CreateOilPatternRequestFactory.Create(rightRatio: -1m));

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e =>
            e.PropertyName == "OilPattern.RightRatio"
            && e.ErrorCode == "OilPatternInput.RightRatioInvalid");
    }

#nullable disable
    [Fact(DisplayName = "Validate should fail with OilPatternRequired error when the oil pattern is missing")]
    public void Validate_ShouldFail_WhenOilPatternIsNull()
    {
        // Arrange
        var request = new CreateOilPatternRequest { OilPattern = null };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("CreateOilPatternRequest.OilPatternRequired");
    }
#nullable enable
}