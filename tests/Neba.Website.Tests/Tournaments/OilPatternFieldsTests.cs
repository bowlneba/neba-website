using System.ComponentModel.DataAnnotations;
using System.Globalization;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments.OilPatterns")]
public sealed class OilPatternFieldsTests
{
    private static OilPatternFormModel Model(
        int length = 40, string volume = "25", string leftRatio = "3", string rightRatio = "3", string? kegelId = null)
        => new()
        {
            Name = " Typhoon ",
            KegelId = kegelId,
            Length = length,
            Volume = decimal.Parse(volume, CultureInfo.InvariantCulture),
            LeftRatio = decimal.Parse(leftRatio, CultureInfo.InvariantCulture),
            RightRatio = decimal.Parse(rightRatio, CultureInfo.InvariantCulture)
        };

    private static List<string?> Errors(OilPatternFormModel model)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        return [.. results.Select(result => result.ErrorMessage)];
    }

    [Theory(DisplayName = "Each limit should be checked")]
    [InlineData(0, "25", "3", "3", "Distance must be 1 to 60 feet.", TestDisplayName = "distance 0")]
    [InlineData(61, "25", "3", "3", "Distance must be 1 to 60 feet.", TestDisplayName = "distance 61")]
    [InlineData(40, "0", "3", "3", "Volume must be above 0 and below 100 mL.", TestDisplayName = "volume 0")]
    [InlineData(40, "100", "3", "3", "Volume must be above 0 and below 100 mL.", TestDisplayName = "volume 100")]
    [InlineData(40, "25.0001", "3", "3", "Volume allows 3 decimal places.", TestDisplayName = "volume decimals")]
    [InlineData(40, "25", "100", "3", "Left ratio must be 0 or more and below 100.", TestDisplayName = "left 100")]
    [InlineData(40, "25", "3.001", "3", "Left ratio allows 2 decimal places.", TestDisplayName = "left decimals")]
    [InlineData(40, "25", "3", "-1", "Right ratio must be 0 or more and below 100.", TestDisplayName = "right -1")]
    [InlineData(40, "25", "3", "3.001", "Right ratio allows 2 decimal places.", TestDisplayName = "right decimals")]
    public void Validate_ShouldRefuse_WhenValueIsOutsideLimits(
        int length, string volume, string leftRatio, string rightRatio, string message)
    {
        // Arrange
        var model = Model(length, volume, leftRatio, rightRatio);

        // Act
        var errors = Errors(model);

        // Assert
        errors.ShouldBe([message]);
    }

    [Fact(DisplayName = "A bad Kegel ID should be refused")]
    public void Validate_ShouldRefuse_WhenKegelIdIsBad()
    {
        // Arrange
        var model = Model(kegelId: "abc");

        // Act
        var errors = Errors(model);

        // Assert
        errors.ShouldBe(["Enter the Kegel ID or the pattern's Kegel link, or leave it blank."]);
    }

    [Fact(DisplayName = "A valid entry should be sent with a trimmed name and the ID from a Kegel link")]
    public void ToInput_ShouldTrimNameAndReadKegelLink()
    {
        // Arrange
        var kegelId = Guid.NewGuid();
        var model = Model(kegelId: "https://patternlibrary.kegel.net/pattern/" + kegelId);

        // Act
        var errors = Errors(model);
        var input = model.ToInput();

        // Assert
        errors.ShouldBeEmpty();
        input.Name.ShouldBe("Typhoon");
        input.KegelId.ShouldBe(kegelId);
    }
}
