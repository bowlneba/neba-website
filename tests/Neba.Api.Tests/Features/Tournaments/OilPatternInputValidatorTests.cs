using System.Globalization;

using Neba.Api.Features.Tournaments;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.OilPatterns;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class OilPatternInputValidatorTests
{
    private readonly OilPatternInputValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed at the highest values allowed")]
    public void Validate_ShouldSucceed_WhenValuesAreAtTheLimits()
    {
        // Arrange
        var input = OilPatternInputFactory.Create(
            name: new string('a', 63), length: 60, volume: 99.999m, leftRatio: 99.99m, rightRatio: 0m, kegelId: Guid.NewGuid());

        // Act
        var result = _validator.Validate(input);

        // Assert
        result.Errors.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Validate should fail when a number is outside its limits or too precise")]
    [InlineData(61, "25", "3", "3", "OilPatternInput.LengthTooLong", TestDisplayName = "length above 60")]
    [InlineData(40, "100", "3", "3", "OilPatternInput.VolumeTooLarge", TestDisplayName = "volume of 100")]
    [InlineData(40, "25.0001", "3", "3", "OilPatternInput.VolumeTooPrecise", TestDisplayName = "volume with 4 decimals")]
    [InlineData(40, "25", "100", "3", "OilPatternInput.LeftRatioTooLarge", TestDisplayName = "left ratio of 100")]
    [InlineData(40, "25", "3.001", "3", "OilPatternInput.LeftRatioTooPrecise", TestDisplayName = "left ratio with 3 decimals")]
    [InlineData(40, "25", "3", "100", "OilPatternInput.RightRatioTooLarge", TestDisplayName = "right ratio of 100")]
    [InlineData(40, "25", "3", "3.001", "OilPatternInput.RightRatioTooPrecise", TestDisplayName = "right ratio with 3 decimals")]
    public void Validate_ShouldFail_WhenNumberIsOutsideLimits(
        int length, string volume, string leftRatio, string rightRatio, string errorCode)
    {
        // Arrange
        var input = OilPatternInputFactory.Create(
            length: length,
            volume: decimal.Parse(volume, CultureInfo.InvariantCulture),
            leftRatio: decimal.Parse(leftRatio, CultureInfo.InvariantCulture),
            rightRatio: decimal.Parse(rightRatio, CultureInfo.InvariantCulture));

        // Act
        var result = _validator.Validate(input);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(errorCode);
    }

    [Fact(DisplayName = "Validate should fail when the Kegel ID is empty")]
    public void Validate_ShouldFail_WhenKegelIdIsEmpty()
    {
        // Arrange
        var input = OilPatternInputFactory.Create(kegelId: Guid.Empty);

        // Act
        var result = _validator.Validate(input);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("OilPatternInput.KegelIdEmpty");
    }
}
