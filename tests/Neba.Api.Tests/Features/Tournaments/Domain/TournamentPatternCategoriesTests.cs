using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentPatternCategoriesTests
{
    [Fact(DisplayName = "Resolve returns the saved categories when there is no pattern")]
    public void Resolve_ShouldReturnSaved_WhenThereIsNoPattern()
    {
        // Arrange
        (int Length, decimal LeftRatio, decimal RightRatio)[] patterns = [];

        // Act
        var (length, ratio) = TournamentPatternCategories.Resolve("Short", "Sport", patterns);

        // Assert
        length.ShouldBe("Short");
        ratio.ShouldBe("Sport");
    }

    [Fact(DisplayName = "Resolve returns the pattern's categories, judged by its higher ratio, when there is one")]
    public void Resolve_ShouldReturnPatternCategories_WhenThereIsOnePattern()
    {
        // Arrange
        (int Length, decimal LeftRatio, decimal RightRatio)[] patterns = [(45, 2m, 9m)];

        // Act
        var (length, ratio) = TournamentPatternCategories.Resolve("Short", "Sport", patterns);

        // Assert
        length.ShouldBe(PatternLengthCategory.LongPattern.Name);
        ratio.ShouldBe(PatternRatioCategory.Recreation.Name);
    }

    [Fact(DisplayName = "Resolve returns the saved categories when there are two patterns")]
    public void Resolve_ShouldReturnSaved_WhenThereAreTwoPatterns()
    {
        // Arrange
        (int Length, decimal LeftRatio, decimal RightRatio)[] patterns = [(45, 9m, 9m), (35, 5m, 5m)];

        // Act
        var (length, ratio) = TournamentPatternCategories.Resolve(null, "Sport", patterns);

        // Assert
        length.ShouldBeNull();
        ratio.ShouldBe("Sport");
    }
}
